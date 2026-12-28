using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporim.Application;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.ProfileWallet.Commands.UpdateMyProfile;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.ProfileWallet.Queries.GetLeaderboard;
using Sporim.Application.Features.ProfileWallet.Queries.GetPublicUserProfile;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Application.Features.Proofs.Queries.GetPublicProof;
using Sporim.Domain.Events.DomainEvents;
using Sporim.Domain.IdentityWallet.DomainEvents;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Predictions.DomainEvents;
using Sporim.Domain.Predictions.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Resolution.DomainEvents;
using Sporim.Infrastructure;
using Sporim.Infrastructure.Options;
using Sporim.Infrastructure.Persistence.Entities;
using Sporim.Infrastructure.Persistence.Outbox;
using Sporim.Infrastructure.Services;
using Xunit;

namespace Sporim.Infrastructure.Tests;

public sealed class OutboxSerializerAndInfrastructureOptionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 28, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void OutboxSerializer_RoundTripsAllDomainEventTypesInDomainAssembly()
    {
        var sampleEvents = new IDomainEvent[]
        {
            new UserRegisteredDomainEvent(UserId.New(), Username.Create("vanya_analyst").Value, AuthProvider.Telegram, Now),
            new UserProfileUpdatedDomainEvent(
                UserId.New(),
                DisplayName.Create("Ваня Аналитик").Value,
                EmailAddress.Create("vanya@sporim.ru").Value,
                MarketAndResultNotificationsEnabled: false,
                OccurredAtUtc: Now,
                AvatarUrl: "https://cdn.sporim.ru/avatars/vanya.png"),
            new EventPublishedDomainEvent(EventId.New(), Now.AddDays(2), Now),
            new EventRejectedDomainEvent(EventId.New(), "Недостаточно чёткие правила", Now),
            new EventAcceptanceClosedDomainEvent(EventId.New(), Now),
            new EventCanceledDomainEvent(EventId.New(), "Матч перенесён", Now),
            new PredictionCreatedDomainEvent(
                PredictionId.New(),
                ShortCode.Create("k9x2mP8q").Value,
                UserId.New(),
                EventId.New(),
                OutcomeId.New(),
                Points.FromTrusted(250),
                Now),
            new PredictionCanceledDomainEvent(
                PredictionId.New(),
                UserId.New(),
                EventId.New(),
                Points.FromTrusted(125),
                Now),
            new EventResolvedDomainEvent(
                EventId.New(),
                ResolutionId.New(),
                OutcomeId.New(),
                UserId.New(),
                Now)
        };

        var allConcreteDomainEventTypes = typeof(IDomainEvent).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t))
            .ToHashSet();

        Assert.Equal(allConcreteDomainEventTypes, sampleEvents.Select(e => e.GetType()).ToHashSet());

        foreach (var original in sampleEvents)
        {
            var outboxMessage = OutboxSerializer.ToOutboxMessage(original);
            var ok = OutboxSerializer.TryDeserialize(outboxMessage, out var restored, out var error);

            Assert.True(ok, error);
            Assert.NotNull(restored);
            Assert.Equal(original, restored);
            Assert.Equal(original.DomainEventId, restored!.DomainEventId);
        }
    }

    [Fact]
    public void OutboxSerializer_SupportsLegacyObjectWrappedValueObjects()
    {
        var userId = UserId.New();
        var domainEventId = Guid.NewGuid();
        var legacyMessage = new OutboxMessageEntity
        {
            Id = domainEventId,
            Type = typeof(UserRegisteredDomainEvent).FullName!,
            OccurredAtUtc = Now,
            PayloadJson =
                $$"""{"domainEventId":"{{domainEventId}}","userId":{"value":"{{userId.Value}}"},"username":{"value":"legacy_user"},"authProvider":1,"occurredAtUtc":"2026-12-28T15:00:00+00:00"}"""
        };

        var ok = OutboxSerializer.TryDeserialize(legacyMessage, out var restored, out var error);

        Assert.True(ok, error);
        var typed = Assert.IsType<UserRegisteredDomainEvent>(restored);
        Assert.Equal("legacy_user", typed.Username.Value);
        Assert.Equal(userId, typed.UserId);
        Assert.Equal(domainEventId, typed.DomainEventId);
    }

    [Fact]
    public void OutboxSerializer_ReturnsFailureForUnknownTypeOrInvalidJson()
    {
        var unknown = new OutboxMessageEntity
        {
            Id = Guid.NewGuid(),
            Type = "Sporim.Domain.NonExistentEvent",
            PayloadJson = "{}",
            OccurredAtUtc = Now
        };
        Assert.False(OutboxSerializer.TryDeserialize(unknown, out _, out var unknownErr));
        Assert.Contains("Unknown domain event type", unknownErr);

        var badJson = new OutboxMessageEntity
        {
            Id = Guid.NewGuid(),
            Type = typeof(EventAcceptanceClosedDomainEvent).FullName!,
            PayloadJson = "{broken json",
            OccurredAtUtc = Now
        };
        Assert.False(OutboxSerializer.TryDeserialize(badJson, out _, out var badJsonErr));
        Assert.Contains("JSON deserialization error", badJsonErr);
    }

    [Fact]
    public void AddInfrastructure_WhenExplicitJwtKeyRequired_ThrowsIfMissingOrTooShort()
    {
        var missingKeyConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=sporim"
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructure(missingKeyConfig, requireExplicitJwtSigningKey: true));

        var shortKeyConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=sporim",
                ["Jwt:SigningKey"] = "too-short"
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructure(shortKeyConfig, requireExplicitJwtSigningKey: true));
    }

    [Fact]
    public void BackgroundJobsOptions_AndNewHandlersAndProcessors_ResolveCorrectly()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BackgroundJobsOptions { OutboxPollingIntervalSeconds = 0 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BackgroundJobsOptions { OutboxMaxAttempts = 0 }.Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BackgroundJobsOptions { EventClosingBatchSize = 0 }.Validate());

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=sporim",
                ["Jwt:SigningKey"] = "sporim-production-signing-key-at-least-32-bytes-long",
                ["BackgroundJobs:Enabled"] = "false"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(config, requireExplicitJwtSigningKey: true);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        Assert.False(sp.GetRequiredService<BackgroundJobsOptions>().Enabled);
        Assert.NotNull(sp.GetRequiredService<IOutboxProcessor>());
        Assert.NotNull(sp.GetRequiredService<IEventAcceptanceCloser>());
        Assert.NotNull(sp.GetRequiredService<IQueryHandler<GetPublicProofQuery, PublicProofReadModel>>());
        Assert.NotNull(sp.GetRequiredService<IQueryHandler<GetPublicUserProfileQuery, UserProfileReadModel>>());
        Assert.NotNull(sp.GetRequiredService<IQueryHandler<GetLeaderboardQuery, IReadOnlyList<LeaderboardEntryReadModel>>>());
    }
}
