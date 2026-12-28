using Sporim.Api.Contracts;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Api.Common;

public static class ApiResultExtensions
{
    public static IResult ToHttpResult<T>(
        this Result<T> result,
        Func<T, object?> mapper,
        int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
        {
            return Results.Json(mapper(result.Value), statusCode: successStatusCode);
        }

        return result.Error!.ToHttpResult();
    }

    public static IResult ToNoContentHttpResult(this Result result)
    {
        return result.IsSuccess
            ? Results.NoContent()
            : result.Error!.ToHttpResult();
    }

    public static IResult ToHttpResult(this DomainError error)
    {
        var (statusCode, code) = MapError(error.Code);
        var fieldErrors = error.FieldErrors is { Count: > 0 }
            ? error.FieldErrors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.Ordinal)
            : null;

        return Results.Json(new ApiError(code, error.Message, fieldErrors), statusCode: statusCode);
    }

    private static (int StatusCode, ErrorCode Code) MapError(DomainErrorCode errorCode)
    {
        return errorCode switch
        {
            DomainErrorCode.ValidationError => (StatusCodes.Status400BadRequest, ErrorCode.ValidationError),
            DomainErrorCode.Unauthorized => (StatusCodes.Status401Unauthorized, ErrorCode.Unauthorized),
            DomainErrorCode.Forbidden => (StatusCodes.Status403Forbidden, ErrorCode.Forbidden),
            DomainErrorCode.EventNotFound => (StatusCodes.Status404NotFound, ErrorCode.EventNotFound),
            DomainErrorCode.ProofNotFound => (StatusCodes.Status404NotFound, ErrorCode.ProofNotFound),
            DomainErrorCode.PredictionNotFound => (StatusCodes.Status404NotFound, ErrorCode.PredictionNotFound),
            DomainErrorCode.UserNotFound => (StatusCodes.Status404NotFound, ErrorCode.UserNotFound),
            DomainErrorCode.PredictionNotCancelable => (StatusCodes.Status409Conflict, ErrorCode.PredictionNotCancelable),
            DomainErrorCode.EventClosed => (StatusCodes.Status409Conflict, ErrorCode.EventClosed),
            DomainErrorCode.CoefficientChanged => (StatusCodes.Status409Conflict, ErrorCode.CoefficientChanged),
            DomainErrorCode.InsufficientBalance => (StatusCodes.Status409Conflict, ErrorCode.InsufficientBalance),
            DomainErrorCode.InvalidDraftState => (StatusCodes.Status409Conflict, ErrorCode.InvalidDraftState),
            _ => (StatusCodes.Status500InternalServerError, ErrorCode.InternalError)
        };
    }
}
