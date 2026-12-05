using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Primitives.Ids;

public readonly record struct LedgerEntryId(Guid Value)
{
    public bool IsEmpty => Value == Guid.Empty;

    public static LedgerEntryId New()
    {
        return new LedgerEntryId(Guid.NewGuid());
    }

    public static Result<LedgerEntryId> Create(Guid value, string fieldName = "ledgerEntryId")
    {
        return value == Guid.Empty
            ? Result<LedgerEntryId>.Failure(DomainError.Validation(fieldName,
                "Идентификатор проводки не может быть пустым."))
            : Result<LedgerEntryId>.Success(new LedgerEntryId(value));
    }

    public override string ToString()
    {
        return Value.ToString();
    }
}
