using FluentValidation.Results;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Application;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Common.Pagination;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.Events.Queries;
using Sporim.Application.Features.Moderation.Queries;
using Sporim.Application.Features.Predictions.Queries;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.Analytics.Policies;
using Sporim.Domain.Events.Repositories;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Predictions;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;
using Sporim.Domain.Resolution.Policies;
using Sporim.Domain.Resolution.Repositories;
using Sporim.Domain.Resolution.Services;
using Sporim.Domain.Sharing;
using Sporim.Infrastructure;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Persistence;
using Sporim.Infrastructure.Persistence.Outbox;
using Xunit;

namespace Sporim.Infrastructure.Tests;

public sealed class DependencyInjectionAndApplicationScaffoldTests
{
    [Fact]
    public void AddApplicationAndAddInfrastructure_ResolvesAllRepositoriesAndServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Port=5432;Database=sporim_test;Username=postgres;Password=postgres"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        // DbContext & Unit of Work
        Assert.NotNull(sp.GetRequiredService<SporimDbContext>());
        Assert.NotNull(sp.GetRequiredService<IUnitOfWork>());

        // All 10 Domain write repositories
        Assert.NotNull(sp.GetRequiredService<IUserRepository>());
        Assert.NotNull(sp.GetRequiredService<IWalletRepository>());
        Assert.NotNull(sp.GetRequiredService<IEventRepository>());
        Assert.NotNull(sp.GetRequiredService<IFavoriteEventRepository>());
        Assert.NotNull(sp.GetRequiredService<IPredictionRepository>());
        Assert.NotNull(sp.GetRequiredService<IEventResolutionRepository>());
        Assert.NotNull(sp.GetRequiredService<IPredictionSettlementRepository>());
        Assert.NotNull(sp.GetRequiredService<IAuditLogRepository>());
        Assert.NotNull(sp.GetRequiredService<IUserStatsRepository>());
        Assert.NotNull(sp.GetRequiredService<IProofMediaRepository>());

        // Outbox & CQRS read repositories
        Assert.NotNull(sp.GetRequiredService<IOutboxMessageRepository>());
        Assert.NotNull(sp.GetRequiredService<IEventReadRepository>());
        Assert.NotNull(sp.GetRequiredService<IPredictionReadRepository>());
        Assert.NotNull(sp.GetRequiredService<IProofReadRepository>());
        Assert.NotNull(sp.GetRequiredService<IWalletReadRepository>());
        Assert.NotNull(sp.GetRequiredService<IUserProfileReadRepository>());
        Assert.NotNull(sp.GetRequiredService<ILeaderboardReadRepository>());
        Assert.NotNull(sp.GetRequiredService<IAuditLogReadRepository>());

        // Domain & infrastructure services
        Assert.NotNull(sp.GetRequiredService<IDateTimeProvider>());
        Assert.NotNull(sp.GetRequiredService<IShortCodeGenerator>());
        Assert.NotNull(sp.GetRequiredService<PredictionPlacementService>());
        Assert.NotNull(sp.GetRequiredService<PredictionCancellationService>());
        Assert.NotNull(sp.GetRequiredService<EventModerationService>());
        Assert.NotNull(sp.GetRequiredService<EventResolutionService>());
        Assert.NotNull(sp.GetRequiredService<EventSettlementService>());
        Assert.NotNull(sp.GetRequiredService<EventRefundService>());
        Assert.NotNull(sp.GetRequiredService<IRankPolicy>());
        Assert.NotNull(sp.GetRequiredService<IPayoutPolicy>());
    }

    [Fact]
    public void AddInfrastructure_WithoutConnectionString_ThrowsInvalidOperationException()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() => services.AddInfrastructure(configuration));
    }

    [Fact]
    public void PaginationParameters_NormalizesDefaultAndOutOfRangeValues()
    {
        var parameterless = new PaginationParameters();
        Assert.Equal(PaginationParameters.DefaultPage, parameterless.Page);
        Assert.Equal(PaginationParameters.DefaultPageSize, parameterless.PageSize);
        Assert.Equal(0, parameterless.Offset);

        var normalizedDefault = default(PaginationParameters).Normalize();
        Assert.Equal(PaginationParameters.DefaultPage, normalizedDefault.Page);
        Assert.Equal(PaginationParameters.DefaultPageSize, normalizedDefault.PageSize);
        Assert.Equal(0, normalizedDefault.Offset);

        var low = new PaginationParameters(0, -5);
        Assert.Equal(PaginationParameters.DefaultPage, low.Page);
        Assert.Equal(PaginationParameters.DefaultPageSize, low.PageSize);
        Assert.Equal(0, low.Offset);

        var high = new PaginationParameters(3, 999);
        Assert.Equal(3, high.Page);
        Assert.Equal(PaginationParameters.MaxPageSize, high.PageSize);
        Assert.Equal(100, high.Offset);
    }

    [Fact]
    public void DatabaseOptions_Validate_RejectsInvalidTimeoutAndRetrySettings()
    {
        var invalidTimeout = new DatabaseOptions
        {
            ConnectionString = "Host=localhost;Database=sporim",
            CommandTimeoutSeconds = 0
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidTimeout.Validate());

        var invalidRetry = new DatabaseOptions
        {
            ConnectionString = "Host=localhost;Database=sporim",
            MaxRetryCount = -1
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidRetry.Validate());
    }

    [Fact]
    public void FluentValidationExtensions_MapsFlatAndNestedFailuresToCamelCaseDomainError()
    {
        var validationResult = new ValidationResult(
        [
            new ValidationFailure("StakeAmount", "Ставка должна быть неотрицательной."),
            new ValidationFailure("Schedule.AcceptUntilUtc", "Дата окончания обязательна."),
            new ValidationFailure("Outcomes[0].Title", "Название исхода обязательно.")
        ]);

        var result = validationResult.ToResult();

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, result.Error!.Code);
        Assert.NotNull(result.Error.FieldErrors);
        Assert.Contains("stakeAmount", result.Error.FieldErrors!.Keys);
        Assert.Contains("schedule.acceptUntilUtc", result.Error.FieldErrors.Keys);
        Assert.Contains("outcomes[0].title", result.Error.FieldErrors.Keys);
    }

    [Fact]
    public void ShortCodeGeneratorAndDateTimeProvider_ProduceValidDomainValues()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=localhost;Port=5432;Database=sporim_test;Username=postgres;Password=postgres"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        var generator = provider.GetRequiredService<IShortCodeGenerator>();
        var clock = provider.GetRequiredService<IDateTimeProvider>();

        var codes = Enumerable.Range(0, 20).Select(_ => generator.Generate().Value).ToHashSet();
        Assert.Equal(20, codes.Count);
        Assert.All(codes, code => Assert.Equal(8, code.Length));
        Assert.Equal(TimeSpan.Zero, clock.UtcNow.Offset);
    }
}
