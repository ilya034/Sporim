using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.DomainEvents;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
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
            email: null,
            new NotificationSettings(MarketAndResultNotificationsEnabled: false),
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
            email: EmailAddress.Create("old@sporim.ru").Value).Value;
        user.ClearDomainEvents();

        var result = user.UpdateProfile(
            DisplayName.Create("Артём").Value,
            email: null,
            new NotificationSettings(MarketAndResultNotificationsEnabled: false),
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
        var debitResult = wallet.DebitForPrediction(Points.FromTrusted(250), predictionId, "Финал турнира", Now.AddMinutes(10));
        Assert.True(debitResult.IsSuccess);
        Assert.Equal(750, wallet.Balance.Value);

        var freeDebitResult = wallet.DebitForPrediction(Points.Zero, PredictionId.New(), "Бесплатный прогноз", Now.AddMinutes(11));
        Assert.True(freeDebitResult.IsSuccess);
        Assert.Equal(750, wallet.Balance.Value);
        Assert.Equal(2, wallet.RecordedEntries.Count);

        var creditResult = wallet.CreditPayout(Points.FromTrusted(420), EventId.New(), "Финал турнира", Now.AddHours(2));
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

        var result = wallet.DebitForPrediction(Points.FromTrusted(150), PredictionId.New(), "Событие", Now.AddMinutes(1));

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
}
