namespace Sporim.Domain.Primitives.Results;

public enum DomainErrorCode
{
    ValidationError,
    Unauthorized,
    Forbidden,
    EventNotFound,
    ProofNotFound,
    EventClosed,
    InsufficientBalance,
    InvalidDraftState,
    InternalError
}
