using Sporim.Domain.Primitives;

namespace Sporim.Domain.IdentityWallet;

public sealed class Wallet : AggregateRoot<UserId>
{
    public const long DefaultWelcomeBonus = 1000;

    private readonly List<LedgerEntry> _recordedEntries = [];

    private Wallet(UserId userId, Points balance, DateTimeOffset updatedAtUtc)
        : base(userId)
    {
        Balance = balance;
        UpdatedAtUtc = updatedAtUtc;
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
            return Result<Wallet>.Failure(DomainError.Validation("userId", "Идентификатор пользователя не может быть пустым."));
        }

        var bonus = welcomeBonus ?? Points.FromTrusted(DefaultWelcomeBonus);
        var wallet = new Wallet(userId, bonus, utcNow);

        if (!bonus.IsZero)
        {
            wallet._recordedEntries.Add(new LedgerEntry(
                LedgerEntryId.New(),
                userId,
                PointsDelta.Credit(bonus),
                LedgerReason.WelcomeBonus,
                LedgerReference.ForSystem(userId),
                description,
                utcNow));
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
            return Result.Failure(DomainError.Validation("predictionId", "Идентификатор прогноза не может быть пустым."));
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

        Balance = updatedBalanceResult.Value;
        UpdatedAtUtc = utcNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            PointsDelta.Debit(stake),
            LedgerReason.PredictionStake,
            LedgerReference.ForPrediction(predictionId),
            $"Прогноз на событие: {eventTitle}",
            utcNow));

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

        Balance = Balance.Add(payout);
        UpdatedAtUtc = utcNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            PointsDelta.Credit(payout),
            LedgerReason.PredictionPayout,
            LedgerReference.ForEvent(eventId),
            $"Выплата за точный прогноз: {eventTitle}",
            utcNow));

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

        Balance = Balance.Add(refundAmount);
        UpdatedAtUtc = utcNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            PointsDelta.Credit(refundAmount),
            LedgerReason.Refund,
            LedgerReference.ForEvent(eventId),
            $"Возврат ставки по отменённому событию: {eventTitle}",
            utcNow));

        return Result.Success();
    }

    public void ClearRecordedEntries() => _recordedEntries.Clear();
}
