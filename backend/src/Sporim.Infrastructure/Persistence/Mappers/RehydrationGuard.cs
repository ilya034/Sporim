using Sporim.Domain.Primitives.Results;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class RehydrationGuard
{
    public static T Unwrap<T>(Result<T> result, string sourceName)
    {
        return result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException(
                $"Ошибка восстановления доменной модели из БД ({sourceName}): {result.Error?.Message}");
    }

    public static Uri? ParseOptionalAbsoluteUri(string? raw, string sourceName)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            ? uri
            : throw new InvalidOperationException(
                $"Ошибка восстановления доменной модели из БД ({sourceName}): некорректный абсолютный URI '{raw}'.");
    }
}
