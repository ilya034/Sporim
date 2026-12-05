using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet;

public sealed class Wallet : AggregateRoot<UserId>
{
    public const long DefaultWelcomeBonus = 1000;

    private readonly List<LedgerEntry> _recordedEntries = [];

    private Wallet(UserId userId, Points balance, DateTimeOffset updatedAtUtc)
        : base(userId)
    {
        Balance = balance;
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public UserId UserId => Id;
    public Points Balance { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<LedgerEntry> RecordedEntries => _recordedEntries.AsReadOnly();

    public static Result<Wallet> CreateWithWelcomeBonus(
        UserId userId,
        DateTimeOffset utcNow,
        Points? welcomeBonus = null,
        string description = "Стартовый бонус при регистрации в «СПОРИМ»")
    {
        if (userId.IsEmpty)
        {
            return Result<Wallet>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var bonus = welcomeBonus ?? Points.FromTrusted(DefaultWelcomeBonus);
        var wallet = new Wallet(userId, bonus, normalizedNow);

        if (!bonus.IsZero)
        {
            var entryDescription = string.IsNullOrWhiteSpace(description)
                ? "Стартовый бонус при регистрации в «СПОРИМ»"
                : description;

            wallet._recordedEntries.Add(new LedgerEntry(
                LedgerEntryId.New(),
                userId,
                PointsDelta.Credit(bonus),
                LedgerReason.WelcomeBonus,
                LedgerReference.ForSystem(userId),
                entryDescription,
                normalizedNow));
        }

        return Result<Wallet>.Success(wallet);
    }

    public static Wallet Rehydrate(UserId userId, Points balance, DateTimeOffset updatedAtUtc)
    {
        if (userId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор пользователя не может быть пустым.", nameof(userId));
        }

        return new Wallet(userId, balance, updatedAtUtc);
    }

    public Result DebitForPrediction(
        Points stake,
        PredictionId predictionId,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        if (predictionId.IsEmpty)
        {
            return Result.Failure(
                DomainError.Validation("predictionId", "Идентификатор прогноза не может быть пустым."));
        }

        if (stake.IsZero)
        {
            return Result.Success();
        }

        var updatedBalanceResult = Balance.Subtract(stake);
        if (updatedBalanceResult.IsFailure)
        {
            return Result.Failure(updatedBalanceResult.Error!);
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var description = string.IsNullOrWhiteSpace(eventTitle)
            ? "Прогноз на событие"
            : $"Прогноз на событие: {eventTitle.Trim()}";

        Balance = updatedBalanceResult.Value;
        UpdatedAtUtc = normalizedNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            PointsDelta.Debit(stake),
            LedgerReason.PredictionStake,
            LedgerReference.ForPrediction(predictionId),
            description,
            normalizedNow));

        return Result.Success();
    }

    public Result CreditPayout(
        Points payout,
        EventId eventId,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        if (eventId.IsEmpty)
        {
            return Result.Failure(DomainError.Validation("eventId", "Идентификатор события не может быть пустым."));
        }

        if (payout.IsZero)
        {
            return Result.Success();
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var description = string.IsNullOrWhiteSpace(eventTitle)
            ? "Выплата за точный прогноз"
            : $"Выплата за точный прогноз: {eventTitle.Trim()}";

        Balance = Balance.Add(payout);
        UpdatedAtUtc = normalizedNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            PointsDelta.Credit(payout),
            LedgerReason.PredictionPayout,
            LedgerReference.ForEvent(eventId),
            description,
            normalizedNow));

        return Result.Success();
    }

    public Result CreditRefund(
        Points refundAmount,
        EventId eventId,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        if (eventId.IsEmpty)
        {
            return Result.Failure(DomainError.Validation("eventId", "Идентификатор события не может быть пустым."));
        }

        if (refundAmount.IsZero)
        {
            return Result.Success();
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var description = string.IsNullOrWhiteSpace(eventTitle)
            ? "Возврат ставки по отменённому событию"
            : $"Возврат ставки по отменённому событию: {eventTitle.Trim()}";

        Balance = Balance.Add(refundAmount);
        UpdatedAtUtc = normalizedNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            PointsDelta.Credit(refundAmount),
            LedgerReason.Refund,
            LedgerReference.ForEvent(eventId),
            description,
            normalizedNow));

        return Result.Success();
    }

    public void ClearRecordedEntries()
    {
        _recordedEntries.Clear();
    }
}
