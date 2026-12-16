namespace Sporim.Domain.Primitives.Results;

public enum DomainErrorCode
{
    ValidationError,
    Unauthorized,
    Forbidden,
    EventNotFound,
    ProofNotFound,
    PredictionNotFound,
    PredictionNotCancelable,
    EventClosed,
    CoefficientChanged,
    InsufficientBalance,
    InvalidDraftState,
    InternalError
}
