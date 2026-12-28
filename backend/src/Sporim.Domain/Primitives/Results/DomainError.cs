namespace Sporim.Domain.Primitives.Results;

public sealed record DomainError(
    DomainErrorCode Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static DomainError Validation(string message, IReadOnlyDictionary<string, string[]>? fieldErrors = null)
    {
        return new DomainError(DomainErrorCode.ValidationError, message, fieldErrors);
    }

    public static DomainError Validation(string fieldName, string fieldErrorMessage, string? message = null)
    {
        return new DomainError(
            DomainErrorCode.ValidationError,
            message ?? fieldErrorMessage,
            new Dictionary<string, string[]> { [fieldName] = [fieldErrorMessage] });
    }

    public static DomainError Unauthorized(string message = "Требуется авторизация.")
    {
        return new DomainError(DomainErrorCode.Unauthorized, message);
    }

    public static DomainError Forbidden(string message)
    {
        return new DomainError(DomainErrorCode.Forbidden, message);
    }

    public static DomainError EventNotFound(string message = "Событие не найдено.")
    {
        return new DomainError(DomainErrorCode.EventNotFound, message);
    }

    public static DomainError ProofNotFound(string message = "Пруф прогноза не найден.")
    {
        return new DomainError(DomainErrorCode.ProofNotFound, message);
    }

    public static DomainError PredictionNotFound(string message = "Прогноз не найден.")
    {
        return new DomainError(DomainErrorCode.PredictionNotFound, message);
    }

    public static DomainError UserNotFound(string message = "Пользователь не найден.")
    {
        return new DomainError(DomainErrorCode.UserNotFound, message);
    }

    public static DomainError PredictionNotCancelable(
        string message = "Ставку можно отменить только до закрытия приёма прогнозов.")
    {
        return new DomainError(DomainErrorCode.PredictionNotCancelable, message);
    }

    public static DomainError EventClosed(string message = "Приём прогнозов на это событие уже закрыт.")
    {
        return new DomainError(DomainErrorCode.EventClosed, message);
    }

    public static DomainError CoefficientChanged(
        string message = "Коэффициент изменился. Проверьте его и подтвердите ставку заново.")
    {
        return new DomainError(DomainErrorCode.CoefficientChanged, message);
    }

    public static DomainError InsufficientBalance(string message = "Недостаточно баллов на балансе.")
    {
        return new DomainError(
            DomainErrorCode.InsufficientBalance,
            message,
            new Dictionary<string, string[]> { ["stake"] = [message] });
    }

    public static DomainError InvalidDraftState(string message)
    {
        return new DomainError(DomainErrorCode.InvalidDraftState, message);
    }

    public static DomainError Internal(string message = "Внутренняя ошибка сервиса.")
    {
        return new DomainError(DomainErrorCode.InternalError, message);
    }
}
