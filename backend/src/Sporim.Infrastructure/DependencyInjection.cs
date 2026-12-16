using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Application.Abstractions.Data;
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
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var dbOptions = ReadDatabaseOptions(configuration);
        if (string.IsNullOrWhiteSpace(dbOptions.ConnectionString))
        {
            throw new InvalidOperationException(
                $"Строка подключения PostgreSQL не настроена. Задайте ConnectionStrings:{DatabaseOptions.DefaultConnectionStringName} или {DatabaseOptions.SectionName}:ConnectionString.");
        }

        return services.AddInfrastructure(dbOptions);
    }

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        DatabaseOptions databaseOptions)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(databaseOptions);

        databaseOptions.Validate();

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

        return services;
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
