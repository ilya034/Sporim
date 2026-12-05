using ShortCode = Sporim.Domain.Predictions.ValueObjects.ShortCode;

namespace Sporim.Domain.Sharing;

public sealed record ProofLink
{
    private ProofLink(ShortCode shortCode)
    {
        ShortCode = shortCode;
    }

    public ShortCode ShortCode { get; }

    public string RelativePath => $"/p/{ShortCode.Value}";

    public static ProofLink For(ShortCode shortCode)
    {
        ArgumentNullException.ThrowIfNull(shortCode);
        return new ProofLink(shortCode);
    }

    public Uri ToAbsoluteUri(Uri publicBaseUri)
    {
        ArgumentNullException.ThrowIfNull(publicBaseUri);
        if (!publicBaseUri.IsAbsoluteUri ||
            (publicBaseUri.Scheme != Uri.UriSchemeHttp && publicBaseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Базовый URL должен быть абсолютным HTTP/HTTPS URL.", nameof(publicBaseUri));
        }

        return new Uri(publicBaseUri, RelativePath);
    }

    public override string ToString()
    {
        return RelativePath;
    }
}
