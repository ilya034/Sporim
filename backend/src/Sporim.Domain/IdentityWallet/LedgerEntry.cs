using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Domain.IdentityWallet;

public sealed class LedgerEntry : Entity<LedgerEntryId>
{
    public const int MaxDescriptionLength = 500;

    internal LedgerEntry(
        LedgerEntryId id,
        UserId userId,
        PointsDelta amountDelta,
        LedgerReason reason,
        LedgerReference reference,
        string description,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException("Идентификатор проводки не может быть пустым.", nameof(id));
        }

        if (userId.IsEmpty)
        {
            throw new ArgumentException("Идентификатор пользователя не может быть пустым.", nameof(userId));
        }

        if (!amountDelta.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(amountDelta),
                "Сумма проводки не может быть равна нулю.");
        }

        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), "Указана неизвестная причина проводки.");
        }

        ArgumentNullException.ThrowIfNull(reference);

        UserId = userId;
        AmountDelta = amountDelta;
        Reason = reason;
        Reference = reference;
        Description = NormalizeDescription(description);
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public UserId UserId { get; }
    public PointsDelta AmountDelta { get; }
    public LedgerReason Reason { get; }
    public LedgerReference Reference { get; }
    public string Description { get; }
    public DateTimeOffset CreatedAtUtc { get; }

    public static LedgerEntry Rehydrate(
        LedgerEntryId id,
        UserId userId,
        PointsDelta amountDelta,
        LedgerReason reason,
        LedgerReference reference,
        string description,
        DateTimeOffset createdAtUtc)
    {
        return new LedgerEntry(id, userId, amountDelta, reason, reference, description, createdAtUtc);
    }

    private static string NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return string.Empty;
        }

        var trimmed = description.Trim();
        return trimmed.Length <= MaxDescriptionLength
            ? trimmed
            : trimmed[..MaxDescriptionLength];
    }
}
