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
