namespace Sporim.Domain.Primitives.Results;

public enum DomainErrorCode
{
    ValidationError,
    Unauthorized,
    Forbidden,
    EventNotFound,
    ProofNotFound,
    PredictionNotFound,
    UserNotFound,
    PredictionNotCancelable,
    EventClosed,
    CoefficientChanged,
    InsufficientBalance,
    InvalidDraftState,
    InternalError
}
