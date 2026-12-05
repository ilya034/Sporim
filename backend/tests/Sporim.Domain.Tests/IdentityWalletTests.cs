using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.DomainEvents;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using Xunit;

namespace Sporim.Domain.Tests;

public sealed class IdentityWalletTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RegisterWithEmail_CreatesUserWithDefaultNotificationsAndRaisesEvent()
    {
        var userId = UserId.New();
        var username = Username.Create("  Vanya_Analyst ").Value;
        var displayName = DisplayName.Create(" Ваня ").Value;
        var email = EmailAddress.Create("Vanya@Sporim.RU").Value;

        var result = User.RegisterWithEmail(userId, username, displayName, email, Now);

        Assert.True(result.IsSuccess);
        var user = result.Value;
        Assert.Equal("vanya_analyst", user.Username.Value);
        Assert.Equal("Ваня", user.DisplayName.Value);
        Assert.Equal("vanya@sporim.ru", user.Email?.Value);
        Assert.True(user.Notifications.MarketAndResultNotificationsEnabled);
        Assert.False(user.HasModerationRights());
        Assert.Contains(user.DomainEvents, e => e is UserRegisteredDomainEvent);
    }

    [Fact]
    public void UpdateProfile_WithoutExternalAuth_RejectsRemovingEmail()
    {
        var user = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("player_one").Value,
            DisplayName.Create("Игрок 1").Value,
            EmailAddress.Create("player1@sporim.ru").Value,
            Now).Value;

        var result = user.UpdateProfile(
            DisplayName.Create("Новое имя").Value,
            null,
            new NotificationSettings(false),
            Now.AddMinutes(5));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, result.Error?.Code);
    }

    [Fact]
    public void UpdateProfile_WithExternalAuth_AllowsUpdatingNameNotificationsAndClearingEmail()
    {
        var user = User.RegisterWithExternalAuth(
            UserId.New(),
            Username.Create("tg_player").Value,
            DisplayName.Create("Старое имя").Value,
            ExternalAuthIdentity.Create(AuthProvider.Telegram, "123456").Value,
            Now,
            EmailAddress.Create("old@sporim.ru").Value).Value;
        user.ClearDomainEvents();

        var result = user.UpdateProfile(
            DisplayName.Create("Артём").Value,
            null,
            new NotificationSettings(false),
            Now.AddHours(1));

        Assert.True(result.IsSuccess);
        Assert.Equal("Артём", user.DisplayName.Value);
        Assert.Null(user.Email);
        Assert.False(user.Notifications.MarketAndResultNotificationsEnabled);
        var updatedEvent = Assert.Single(user.DomainEvents);
        Assert.IsType<UserProfileUpdatedDomainEvent>(updatedEvent);
    }

    [Fact]
    public void Wallet_WelcomeBonusDebitAndCredit_RecordsAppendOnlyLedgerEntries()
    {
        var userId = UserId.New();
        var wallet = Wallet.CreateWithWelcomeBonus(userId, Now).Value;

        Assert.Equal(Wallet.DefaultWelcomeBonus, wallet.Balance.Value);
        Assert.Single(wallet.RecordedEntries);

        var predictionId = PredictionId.New();
        var debitResult =
            wallet.DebitForPrediction(Points.FromTrusted(250), predictionId, "Финал турнира", Now.AddMinutes(10));
        Assert.True(debitResult.IsSuccess);
        Assert.Equal(750, wallet.Balance.Value);

        var freeDebitResult =
            wallet.DebitForPrediction(Points.Zero, PredictionId.New(), "Бесплатный прогноз", Now.AddMinutes(11));
        Assert.True(freeDebitResult.IsSuccess);
        Assert.Equal(750, wallet.Balance.Value);
        Assert.Equal(2, wallet.RecordedEntries.Count);

        var creditResult =
            wallet.CreditPayout(Points.FromTrusted(420), EventId.New(), "Финал турнира", Now.AddHours(2));
        Assert.True(creditResult.IsSuccess);
        Assert.Equal(1170, wallet.Balance.Value);
        Assert.Equal(3, wallet.RecordedEntries.Count);
        Assert.Equal(1170, wallet.RecordedEntries.Sum(e => e.AmountDelta.Value));
    }

    [Fact]
    public void Wallet_DebitExceedingBalance_ReturnsInsufficientBalanceWithoutChangingState()
    {
        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(100)).Value;
        wallet.ClearRecordedEntries();

        var result =
            wallet.DebitForPrediction(Points.FromTrusted(150), PredictionId.New(), "Событие", Now.AddMinutes(1));

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.InsufficientBalance, result.Error?.Code);
        Assert.Equal(100, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);
    }

    [Fact]
    public void Points_RejectsNegativeValue()
    {
        var result = Points.Create(-10);

        Assert.True(result.IsFailure);
        Assert.Equal(DomainErrorCode.ValidationError, result.Error?.Code);
    }

    [Fact]
    public void EmailAddress_RejectsDomainWithoutDotAndLocalTimestampsNormalizeToUtc()
    {
        Assert.True(EmailAddress.Create("a.b@localhost").IsFailure);
        Assert.True(EmailAddress.Create("user@.example.com").IsFailure);
        Assert.True(EmailAddress.Create("user@example..com").IsFailure);
        Assert.True(EmailAddress.Create("a.b@sporim.ru").IsSuccess);

        var localTime = new DateTimeOffset(2026, 12, 5, 15, 0, 0, TimeSpan.FromHours(5));
        var user = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("utc_user").Value,
            DisplayName.Create("Игрок").Value,
            EmailAddress.Create("utc@sporim.ru").Value,
            localTime).Value;

        Assert.Equal(TimeSpan.Zero, user.CreatedAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, user.UpdatedAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, user.DomainEvents.Single().OccurredAtUtc.Offset);

        var wallet = Wallet.CreateWithWelcomeBonus(user.Id, localTime).Value;
        Assert.Equal(TimeSpan.Zero, wallet.UpdatedAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, wallet.RecordedEntries.Single().CreatedAtUtc.Offset);
    }

    [Fact]
    public void User_AvatarValidationAndExternalAuthLinking_EnforceInvariantsAndIdempotency()
    {
        var user = User.RegisterWithEmail(
            UserId.New(),
            Username.Create("avatar_user").Value,
            DisplayName.Create("Игрок").Value,
            EmailAddress.Create("avatar@sporim.ru").Value,
            Now).Value;
        user.ClearDomainEvents();

        Assert.True(user.ChangeAvatar("javascript:alert(1)", Now).IsFailure);
        Assert.True(user.ChangeAvatar("/relative/path.png", Now).IsFailure);

        var avatarChange = user.ChangeAvatar("https://cdn.sporim.ru/avatars/1.png", Now.AddMinutes(5));
        Assert.True(avatarChange.IsSuccess);
        Assert.Equal("https://cdn.sporim.ru/avatars/1.png", user.AvatarUrl);
        Assert.Single(user.DomainEvents, e => e is UserProfileUpdatedDomainEvent);

        user.ClearDomainEvents();
        Assert.True(user.ChangeAvatar("https://cdn.sporim.ru/avatars/1.png", Now.AddMinutes(6)).IsSuccess);
        Assert.Empty(user.DomainEvents);

        var tgIdentity = ExternalAuthIdentity.Create(AuthProvider.Telegram, "998877").Value;
        var vkIdentity = ExternalAuthIdentity.Create(AuthProvider.Vk, "112233").Value;

        Assert.True(user.LinkExternalAuth(tgIdentity, Now.AddMinutes(7)).IsSuccess);
        Assert.True(user.LinkExternalAuth(tgIdentity, Now.AddMinutes(8)).IsSuccess);
        Assert.True(user.LinkExternalAuth(vkIdentity, Now.AddMinutes(9)).IsFailure);
    }

    [Fact]
    public void Wallet_OperationsAreIdempotentAndPreventPayoutRefundConflict()
    {
        Assert.False(default(PointsDelta).IsValid);

        var wallet = Wallet.CreateWithWelcomeBonus(UserId.New(), Now, Points.FromTrusted(1000)).Value;
        wallet.ClearRecordedEntries();

        var predictionId = PredictionId.New();
        Assert.True(wallet.DebitForPrediction(Points.FromTrusted(300), predictionId, "Матч", Now).IsSuccess);
        wallet.ClearRecordedEntries();

        // Idempotent replay with same predictionId and stake does not deduct again
        Assert.True(wallet.DebitForPrediction(Points.FromTrusted(300), predictionId, "Матч", Now.AddSeconds(5))
            .IsSuccess);
        Assert.Equal(700, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);

        // Conflicting stake for the same predictionId fails
        Assert.True(wallet.DebitForPrediction(Points.FromTrusted(200), predictionId, "Матч", Now.AddSeconds(6))
            .IsFailure);

        var resolvedEventId = EventId.New();
        Assert.True(wallet.CreditPayout(Points.FromTrusted(500), resolvedEventId, "Матч", Now.AddHours(1)).IsSuccess);
        wallet.ClearRecordedEntries();

        // Duplicate payout retry is idempotent
        Assert.True(wallet.CreditPayout(Points.FromTrusted(500), resolvedEventId, "Матч", Now.AddHours(1).AddSeconds(5))
            .IsSuccess);
        Assert.Equal(1200, wallet.Balance.Value);
        Assert.Empty(wallet.RecordedEntries);

        // Refund on an already paid-out event is rejected
        var refundConflict = wallet.CreditRefund(Points.FromTrusted(300), resolvedEventId, "Матч", Now.AddHours(2));
        Assert.True(refundConflict.IsFailure);
        Assert.Equal(DomainErrorCode.InvalidDraftState, refundConflict.Error?.Code);
    }
}
