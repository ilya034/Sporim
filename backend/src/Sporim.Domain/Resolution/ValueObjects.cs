using Sporim.Domain.Primitives;

namespace Sporim.Domain.Resolution;

public sealed record FactSummary
{
    public const int MinLength = 5;
    public const int MaxLength = 2000;

    private FactSummary(string value) => Value = value;

    public string Value { get; }

    public static Result<FactSummary> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<FactSummary>.Failure(DomainError.Validation(
                "factSummary",
                $"Описание свершившегося факта должно содержать минимум {MinLength} символов."));
        }

        var normalized = raw.Trim();
        if (normalized.Length is < MinLength or > MaxLength)
        {
            return Result<FactSummary>.Failure(DomainError.Validation(
                "factSummary",
                $"Описание свершившегося факта должно содержать от {MinLength} до {MaxLength} символов."));
        }

        return Result<FactSummary>.Success(new FactSummary(normalized));
    }

    public override string ToString() => Value;
}

public sealed record ProofSourceUrl
{
    private ProofSourceUrl(Uri value) => Value = value;

    public Uri Value { get; }

    public static Result<ProofSourceUrl?> CreateOptional(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<ProofSourceUrl?>.Success(null);
        }

        var trimmed = raw.Trim();
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return Result<ProofSourceUrl?>.Failure(DomainError.Validation(
                "sourceUrl",
                "Ссылка на источник результата должна быть корректным HTTP/HTTPS URL."));
        }

        return Result<ProofSourceUrl?>.Success(new ProofSourceUrl(uri));
    }

    public override string ToString() => Value.AbsoluteUri;
}
