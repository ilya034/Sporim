using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Resolution.ValueObjects;

public sealed record ProofSourceUrl
{
    private ProofSourceUrl(Uri value)
    {
        Value = value;
    }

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

    public override string ToString()
    {
        return Value.AbsoluteUri;
    }
}
