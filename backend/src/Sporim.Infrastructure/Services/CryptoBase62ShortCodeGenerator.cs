using System.Security.Cryptography;
using Sporim.Domain.Predictions;
using Sporim.Domain.Predictions.ValueObjects;

namespace Sporim.Infrastructure.Services;

internal sealed class CryptoBase62ShortCodeGenerator : IShortCodeGenerator
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public ShortCode Generate()
    {
        Span<char> buffer = stackalloc char[ShortCode.Length];
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return ShortCode.Create(new string(buffer)).Value;
    }
}
