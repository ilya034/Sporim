using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet;

public sealed class Wallet : AggregateRoot<UserId>
{
    public const long DefaultWelcomeBonus = 1000;
    private readonly Dictionary<(LedgerReason Reason, LedgerReference Reference), long> _appliedOperations = [];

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

            var reference = LedgerReference.ForSystem(userId);
            var delta = PointsDelta.Credit(bonus);

            wallet._recordedEntries.Add(new LedgerEntry(
                LedgerEntryId.New(),
                userId,
                delta,
                LedgerReason.WelcomeBonus,
                reference,
                entryDescription,
                normalizedNow));
            wallet._appliedOperations[(LedgerReason.WelcomeBonus, reference)] = delta.Value;
        }

        return Result<Wallet>.Success(wallet);
    }

    public static Wallet Rehydrate(
        UserId userId,
        Points balance,
        DateTimeOffset updatedAtUtc,
        IEnumerable<(LedgerReason Reason, LedgerReference Reference, PointsDelta AmountDelta)>? existingOperations =
            null)
    {
        if (userId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор пользователя не может быть пустым.", nameof(userId));
        }

        var wallet = new Wallet(userId, balance, updatedAtUtc);

        if (existingOperations is not null)
        {
            foreach (var (reason, reference, amountDelta) in existingOperations)
            {
                ArgumentNullException.ThrowIfNull(reference);
                if (!Enum.IsDefined(reason))
                {
                    throw new ArgumentOutOfRangeException(nameof(existingOperations),
                        "Указана неизвестная причина проводки.");
                }

                if (!amountDelta.IsValid)
                {
                    throw new ArgumentOutOfRangeException(nameof(existingOperations),
                        "Сумма исторической проводки не может быть равна нулю.");
                }

                wallet._appliedOperations[(reason, reference)] = amountDelta.Value;
            }
        }

        return wallet;
    }

    public bool HasAppliedOperation(LedgerReason reason, LedgerReference reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        return _appliedOperations.ContainsKey((reason, reference));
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

        var reference = LedgerReference.ForPrediction(predictionId);
        var expectedDelta = checked(-stake.Value);

        if (_appliedOperations.TryGetValue((LedgerReason.PredictionStake, reference), out var existingDelta))
        {
            return existingDelta == expectedDelta
                ? Result.Success()
                : Result.Failure(DomainError.Validation(
                    "predictionId",
                    "Ставка по данному прогнозу уже была списана с другой суммой."));
        }

        if (stake.IsZero)
        {
            _appliedOperations[(LedgerReason.PredictionStake, reference)] = 0L;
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

        var delta = PointsDelta.Debit(stake);
        Balance = updatedBalanceResult.Value;
        UpdatedAtUtc = normalizedNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            delta,
            LedgerReason.PredictionStake,
            reference,
            description,
            normalizedNow));
        _appliedOperations[(LedgerReason.PredictionStake, reference)] = delta.Value;

        return Result.Success();
    }

    public Result CreditPayout(
        Points payout,
        PredictionId predictionId,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        if (predictionId.IsEmpty)
        {
            return Result.Failure(
                DomainError.Validation("predictionId", "Идентификатор прогноза не может быть пустым."));
        }

        return CreditPayoutByReference(payout, LedgerReference.ForPrediction(predictionId), eventTitle, utcNow);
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

        return CreditPayoutByReference(payout, LedgerReference.ForEvent(eventId), eventTitle, utcNow);
    }

    public Result CreditRefund(
        Points refundAmount,
        PredictionId predictionId,
        string eventTitle,
        DateTimeOffset utcNow,
        string? customDescription = null)
    {
        if (predictionId.IsEmpty)
        {
            return Result.Failure(
                DomainError.Validation("predictionId", "Идентификатор прогноза не может быть пустым."));
        }

        return CreditRefundByReference(
            refundAmount,
            LedgerReference.ForPrediction(predictionId),
            eventTitle,
            utcNow,
            customDescription);
    }

    public Result CreditPredictionCancellationRefund(
        Points refundAmount,
        PredictionId predictionId,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        var description = string.IsNullOrWhiteSpace(eventTitle)
            ? "Частичный возврат за отмену ставки"
            : $"Частичный возврат за отмену ставки: {eventTitle.Trim()}";

        return CreditRefund(refundAmount, predictionId, eventTitle, utcNow, description);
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

        return CreditRefundByReference(refundAmount, LedgerReference.ForEvent(eventId), eventTitle, utcNow, null);
    }

    private Result CreditPayoutByReference(
        Points payout,
        LedgerReference reference,
        string eventTitle,
        DateTimeOffset utcNow)
    {
        if (_appliedOperations.ContainsKey((LedgerReason.Refund, reference)))
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Невозможно начислить выплату по операции, по которой уже выполнен возврат ставки."));
        }

        if (_appliedOperations.TryGetValue((LedgerReason.PredictionPayout, reference), out var existingDelta))
        {
            return existingDelta == payout.Value
                ? Result.Success()
                : Result.Failure(DomainError.Validation(
                    "payout",
                    "Выплата по данной операции уже была начислена с другой суммой."));
        }

        if (payout.IsZero)
        {
            return Result.Success();
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var description = string.IsNullOrWhiteSpace(eventTitle)
            ? "Выплата за точный прогноз"
            : $"Выплата за точный прогноз: {eventTitle.Trim()}";

        var delta = PointsDelta.Credit(payout);
        Balance = Balance.Add(payout);
        UpdatedAtUtc = normalizedNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            delta,
            LedgerReason.PredictionPayout,
            reference,
            description,
            normalizedNow));
        _appliedOperations[(LedgerReason.PredictionPayout, reference)] = delta.Value;

        return Result.Success();
    }

    private Result CreditRefundByReference(
        Points refundAmount,
        LedgerReference reference,
        string eventTitle,
        DateTimeOffset utcNow,
        string? customDescription)
    {
        if (_appliedOperations.ContainsKey((LedgerReason.PredictionPayout, reference)))
        {
            return Result.Failure(DomainError.InvalidDraftState(
                "Невозможно выполнить возврат ставки по операции, по которой уже начислена выплата."));
        }

        if (_appliedOperations.TryGetValue((LedgerReason.Refund, reference), out var existingDelta))
        {
            return existingDelta == refundAmount.Value
                ? Result.Success()
                : Result.Failure(DomainError.Validation(
                    "refundAmount",
                    "Возврат по данной операции уже был начислен с другой суммой."));
        }

        if (refundAmount.IsZero)
        {
            return Result.Success();
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var description = !string.IsNullOrWhiteSpace(customDescription)
            ? customDescription.Trim()
            : string.IsNullOrWhiteSpace(eventTitle)
                ? "Возврат ставки по отменённому событию"
                : $"Возврат ставки по отменённому событию: {eventTitle.Trim()}";

        var delta = PointsDelta.Credit(refundAmount);
        Balance = Balance.Add(refundAmount);
        UpdatedAtUtc = normalizedNow;
        _recordedEntries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            UserId,
            delta,
            LedgerReason.Refund,
            reference,
            description,
            normalizedNow));
        _appliedOperations[(LedgerReason.Refund, reference)] = delta.Value;

        return Result.Success();
    }

    public void ClearRecordedEntries()
    {
        _recordedEntries.Clear();
    }
}
