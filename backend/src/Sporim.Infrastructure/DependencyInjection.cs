using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Features.Auth;
using Sporim.Application.Features.Events.Queries;
using Sporim.Application.Features.Moderation.Queries;
using Sporim.Application.Features.Predictions.Queries;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Persistence;
using Sporim.Infrastructure.Persistence.Outbox;
using Sporim.Infrastructure.Persistence.ReadRepositories;
using Sporim.Infrastructure.Persistence.Repositories;
using Sporim.Infrastructure.Services;

namespace Sporim.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool requireExplicitJwtSigningKey = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var dbOptions = ReadDatabaseOptions(configuration);
        if (string.IsNullOrWhiteSpace(dbOptions.ConnectionString))
        {
            throw new InvalidOperationException(
                $"Строка подключения PostgreSQL не настроена. Задайте ConnectionStrings:{DatabaseOptions.DefaultConnectionStringName} или {DatabaseOptions.SectionName}:ConnectionString.");
        }

        var jwtOptions = ReadJwtOptions(configuration, requireExplicitJwtSigningKey);
        var emailOtpOptions = ReadEmailOtpOptions(configuration);
        var emailDeliveryOptions = ReadEmailDeliveryOptions(configuration);
        var backgroundJobsOptions = ReadBackgroundJobsOptions(configuration);

        return services.AddInfrastructure(
            dbOptions,
            jwtOptions,
            emailOtpOptions,
            backgroundJobsOptions,
            emailDeliveryOptions);
    }

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        DatabaseOptions databaseOptions,
        JwtOptions? jwtOptions = null,
        EmailOtpOptions? emailOtpOptions = null,
        BackgroundJobsOptions? backgroundJobsOptions = null,
        EmailDeliveryOptions? emailDeliveryOptions = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(databaseOptions);

        databaseOptions.Validate();

        var resolvedJwtOptions = jwtOptions ?? CreateEphemeralJwtOptions();
        resolvedJwtOptions.Validate();

        var resolvedEmailOtpOptions = emailOtpOptions ?? new EmailOtpOptions();
        resolvedEmailOtpOptions.Validate();

        var resolvedEmailDeliveryOptions = emailDeliveryOptions ?? new EmailDeliveryOptions();
        resolvedEmailDeliveryOptions.Validate();

        var resolvedBackgroundJobsOptions = backgroundJobsOptions ?? new BackgroundJobsOptions();
        resolvedBackgroundJobsOptions.Validate();

        services.AddSingleton(resolvedJwtOptions);
        services.AddSingleton(resolvedEmailOtpOptions);
        services.AddSingleton(resolvedEmailDeliveryOptions);
        services.AddSingleton(resolvedBackgroundJobsOptions);

        services.AddDbContext<SporimDbContext>(options =>
        {
            options.UseNpgsql(databaseOptions.ConnectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(SporimDbContext).Assembly.FullName);
                npgsql.CommandTimeout(databaseOptions.CommandTimeoutSeconds);
                if (databaseOptions.MaxRetryCount > 0)
                {
                    npgsql.EnableRetryOnFailure(
                        databaseOptions.MaxRetryCount,
                        TimeSpan.FromSeconds(databaseOptions.MaxRetryDelaySeconds),
                        errorCodesToAdd: null);
                }
            });

            if (databaseOptions.EnableDetailedErrors)
            {
                options.EnableDetailedErrors();
            }

            if (databaseOptions.EnableSensitiveDataLogging)
            {
                options.EnableSensitiveDataLogging();
            }
        });

        services.AddDataAccessServices();
        return services;
    }

    internal static IServiceCollection AddDataAccessServices(this IServiceCollection services)
    {
        // Unit of Work
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        // Write repositories (Domain contracts)
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IFavoriteEventRepository, FavoriteEventRepository>();
        services.AddScoped<IPredictionRepository, PredictionRepository>();
        services.AddScoped<IEventResolutionRepository, EventResolutionRepository>();
        services.AddScoped<IPredictionSettlementRepository, PredictionSettlementRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUserStatsRepository, UserStatsRepository>();
        services.AddScoped<IProofMediaRepository, ProofMediaRepository>();

        // Outbox store
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();

        // Read repositories (CQRS query side)
        services.AddScoped<IEventReadRepository, EventReadRepository>();
        services.AddScoped<IPredictionReadRepository, PredictionReadRepository>();
        services.AddScoped<IProofReadRepository, ProofReadRepository>();
        services.AddScoped<IWalletReadRepository, WalletReadRepository>();
        services.AddScoped<IUserProfileReadRepository, UserProfileReadRepository>();
        services.AddScoped<ILeaderboardReadRepository, LeaderboardReadRepository>();
        services.AddScoped<IAuditLogReadRepository, AuditLogReadRepository>();

        // Core infrastructure services
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IShortCodeGenerator, CryptoBase62ShortCodeGenerator>();

        // Auth services (JWT + dev OAuth/Email OTP + optional HTTPS email delivery)
        services.AddSingleton<IAuthTokenService, JwtAuthTokenService>();
        services.AddSingleton<IExternalAuthValidator, DevExternalAuthValidator>();
        services.AddSingleton<IEmailOtpSender>(sp =>
        {
            var deliveryOptions = sp.GetRequiredService<EmailDeliveryOptions>();
            return deliveryOptions.IsEnabled
                ? new HttpEmailOtpSender(
                    deliveryOptions,
                    sp.GetService<Microsoft.Extensions.Logging.ILogger<HttpEmailOtpSender>>())
                : NoOpEmailOtpSender.Instance;
        });
        services.AddSingleton<IEmailOtpService, InMemoryEmailOtpService>();

        // Background job processors
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<IEventAcceptanceCloser, EventAcceptanceCloser>();

        return services;
    }

    private static JwtOptions ReadJwtOptions(IConfiguration configuration, bool requireExplicitSigningKey)
    {
        var section = configuration.GetSection(JwtOptions.SectionName);
        var signingKey = section[nameof(JwtOptions.SigningKey)];

        if (requireExplicitSigningKey && string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException(
                $"Jwt:SigningKey обязателен вне окружения Development и должен быть не короче {JwtOptions.MinSigningKeyBytes} байт (UTF-8).");
        }

        return new JwtOptions
        {
            Issuer = string.IsNullOrWhiteSpace(section[nameof(JwtOptions.Issuer)])
                ? JwtOptions.DefaultIssuer
                : section[nameof(JwtOptions.Issuer)]!,
            Audience = string.IsNullOrWhiteSpace(section[nameof(JwtOptions.Audience)])
                ? JwtOptions.DefaultAudience
                : section[nameof(JwtOptions.Audience)]!,
            SigningKey = string.IsNullOrWhiteSpace(signingKey)
                ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                : signingKey,
            AccessTokenLifetimeMinutes = ParseInt(
                section[nameof(JwtOptions.AccessTokenLifetimeMinutes)],
                JwtOptions.DefaultAccessTokenLifetimeMinutes)
        };
    }

    private static BackgroundJobsOptions ReadBackgroundJobsOptions(IConfiguration configuration)
    {
        var section = configuration.GetSection(BackgroundJobsOptions.SectionName);

        return new BackgroundJobsOptions
        {
            Enabled = ParseBool(section[nameof(BackgroundJobsOptions.Enabled)], true),
            OutboxPollingIntervalSeconds = ParseInt(
                section[nameof(BackgroundJobsOptions.OutboxPollingIntervalSeconds)],
                BackgroundJobsOptions.DefaultOutboxPollingIntervalSeconds),
            OutboxBatchSize = ParseInt(
                section[nameof(BackgroundJobsOptions.OutboxBatchSize)],
                BackgroundJobsOptions.DefaultOutboxBatchSize),
            OutboxMaxAttempts = ParseInt(
                section[nameof(BackgroundJobsOptions.OutboxMaxAttempts)],
                BackgroundJobsOptions.DefaultOutboxMaxAttempts),
            EventClosingIntervalSeconds = ParseInt(
                section[nameof(BackgroundJobsOptions.EventClosingIntervalSeconds)],
                BackgroundJobsOptions.DefaultEventClosingIntervalSeconds),
            EventClosingBatchSize = ParseInt(
                section[nameof(BackgroundJobsOptions.EventClosingBatchSize)],
                BackgroundJobsOptions.DefaultEventClosingBatchSize)
        };
    }

    private static JwtOptions CreateEphemeralJwtOptions()
    {
        return new JwtOptions
        {
            SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        };
    }

    private static EmailOtpOptions ReadEmailOtpOptions(IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOtpOptions.SectionName);

        return new EmailOtpOptions
        {
            CooldownSeconds = ParseInt(
                section[nameof(EmailOtpOptions.CooldownSeconds)],
                EmailOtpOptions.DefaultCooldownSeconds),
            CodeLifetimeSeconds = ParseInt(
                section[nameof(EmailOtpOptions.CodeLifetimeSeconds)],
                EmailOtpOptions.DefaultCodeLifetimeSeconds),
            DevFixedCode = section[nameof(EmailOtpOptions.DevFixedCode)]
        };
    }

    private static EmailDeliveryOptions ReadEmailDeliveryOptions(IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailDeliveryOptions.SectionName);

        return new EmailDeliveryOptions
        {
            Provider = string.IsNullOrWhiteSpace(section[nameof(EmailDeliveryOptions.Provider)])
                ? EmailDeliveryOptions.ProviderNone
                : section[nameof(EmailDeliveryOptions.Provider)]!,
            FromEmail = section[nameof(EmailDeliveryOptions.FromEmail)],
            FromName = string.IsNullOrWhiteSpace(section[nameof(EmailDeliveryOptions.FromName)])
                ? EmailDeliveryOptions.DefaultFromName
                : section[nameof(EmailDeliveryOptions.FromName)]!,
            ApiKey = section[nameof(EmailDeliveryOptions.ApiKey)],
            ApiUrl = section[nameof(EmailDeliveryOptions.ApiUrl)],
            EmailJsServiceId = section[nameof(EmailDeliveryOptions.EmailJsServiceId)],
            EmailJsTemplateId = section[nameof(EmailDeliveryOptions.EmailJsTemplateId)],
            EmailJsPublicKey = section[nameof(EmailDeliveryOptions.EmailJsPublicKey)],
            EmailJsPrivateKey = section[nameof(EmailDeliveryOptions.EmailJsPrivateKey)],
            TimeoutSeconds = ParseInt(
                section[nameof(EmailDeliveryOptions.TimeoutSeconds)],
                EmailDeliveryOptions.DefaultTimeoutSeconds)
        };
    }

    private static DatabaseOptions ReadDatabaseOptions(IConfiguration configuration)
    {
        var section = configuration.GetSection(DatabaseOptions.SectionName);
        var connectionString = section[nameof(DatabaseOptions.ConnectionString)]
            ?? configuration.GetConnectionString(DatabaseOptions.DefaultConnectionStringName);

        return new DatabaseOptions
        {
            ConnectionString = connectionString,
            MaxRetryCount = ParseInt(section[nameof(DatabaseOptions.MaxRetryCount)], DatabaseOptions.DefaultMaxRetryCount),
            MaxRetryDelaySeconds = ParseInt(
                section[nameof(DatabaseOptions.MaxRetryDelaySeconds)],
                DatabaseOptions.DefaultMaxRetryDelaySeconds),
            CommandTimeoutSeconds = ParseInt(
                section[nameof(DatabaseOptions.CommandTimeoutSeconds)],
                DatabaseOptions.DefaultCommandTimeoutSeconds),
            EnableDetailedErrors = ParseBool(section[nameof(DatabaseOptions.EnableDetailedErrors)], false),
            EnableSensitiveDataLogging = ParseBool(section[nameof(DatabaseOptions.EnableSensitiveDataLogging)], false)
        };
    }

    private static int ParseInt(string? raw, int fallback)
    {
        return int.TryParse(raw, out var value) ? value : fallback;
    }

    private static bool ParseBool(string? raw, bool fallback)
    {
        return bool.TryParse(raw, out var value) ? value : fallback;
    }
}
