namespace Sporim.Domain.Primitives;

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

public sealed record DomainError(
    DomainErrorCode Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static DomainError Validation(string message, IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(DomainErrorCode.ValidationError, message, fieldErrors);

    public static DomainError Validation(string fieldName, string fieldErrorMessage, string? message = null) =>
        new(
            DomainErrorCode.ValidationError,
            message ?? fieldErrorMessage,
            new Dictionary<string, string[]> { [fieldName] = [fieldErrorMessage] });

    public static DomainError Forbidden(string message) =>
        new(DomainErrorCode.Forbidden, message);

    public static DomainError EventClosed(string message = "Приём прогнозов на это событие уже закрыт.") =>
        new(DomainErrorCode.EventClosed, message);

    public static DomainError InsufficientBalance(string message = "Недостаточно баллов на балансе.") =>
        new(
            DomainErrorCode.InsufficientBalance,
            message,
            new Dictionary<string, string[]> { ["stake"] = [message] });

    public static DomainError InvalidDraftState(string message) =>
        new(DomainErrorCode.InvalidDraftState, message);
}
