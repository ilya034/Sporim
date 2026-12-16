using FluentValidation.Results;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Common.Validation;

public static class FluentValidationExtensions
{
    private const string DefaultValidationMessage = "Ошибка валидации входных данных.";

    public static DomainError ToDomainError(
        this ValidationResult validationResult,
        string defaultMessage = DefaultValidationMessage)
    {
        ArgumentNullException.ThrowIfNull(validationResult);

        var fieldErrors = validationResult.Errors
            .GroupBy(e => ToCamelCasePath(e.PropertyName), StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray(),
                StringComparer.Ordinal);

        var message = validationResult.Errors.FirstOrDefault()?.ErrorMessage ?? defaultMessage;
        return DomainError.Validation(message, fieldErrors);
    }

    public static Result ToResult(
        this ValidationResult validationResult,
        string defaultMessage = DefaultValidationMessage)
    {
        ArgumentNullException.ThrowIfNull(validationResult);

        return validationResult.IsValid
            ? Result.Success()
            : Result.Failure(validationResult.ToDomainError(defaultMessage));
    }

    public static Result<T> ToFailureResult<T>(
        this ValidationResult validationResult,
        string defaultMessage = DefaultValidationMessage)
    {
        ArgumentNullException.ThrowIfNull(validationResult);

        return Result<T>.Failure(validationResult.ToDomainError(defaultMessage));
    }

    private static string ToCamelCasePath(string propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            return "request";
        }

        var segments = propertyName.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
        {
            return "request";
        }

        for (var i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];
            segments[i] = segment.Length == 1
                ? segment.ToLowerInvariant()
                : char.ToLowerInvariant(segment[0]) + segment[1..];
        }

        return string.Join('.', segments);
    }
}
