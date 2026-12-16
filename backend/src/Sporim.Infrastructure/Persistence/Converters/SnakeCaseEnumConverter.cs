using System.Text;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Sporim.Infrastructure.Persistence.Converters;

internal sealed class SnakeCaseEnumConverter<TEnum> : ValueConverter<TEnum, string>
    where TEnum : struct, Enum
{
    private static readonly Dictionary<TEnum, string> ToStringMap;
    private static readonly Dictionary<string, TEnum> FromStringMap;

    static SnakeCaseEnumConverter()
    {
        var values = Enum.GetValues<TEnum>();
        ToStringMap = new Dictionary<TEnum, string>(values.Length);
        FromStringMap = new Dictionary<string, TEnum>(values.Length, StringComparer.OrdinalIgnoreCase);

        foreach (var value in values)
        {
            var snake = ToSnakeCase(value.ToString());
            ToStringMap[value] = snake;
            FromStringMap[snake] = value;
        }
    }

    public static SnakeCaseEnumConverter<TEnum> Instance { get; } = new();

    public SnakeCaseEnumConverter()
        : base(
            value => Serialize(value),
            raw => Deserialize(raw))
    {
    }

    private static string Serialize(TEnum value)
    {
        return ToStringMap.TryGetValue(value, out var mapped)
            ? mapped
            : throw new ArgumentOutOfRangeException(nameof(value), value, $"Unsupported {typeof(TEnum).Name} value.");
    }

    private static TEnum Deserialize(string raw)
    {
        return FromStringMap.TryGetValue(raw, out var mapped)
            ? mapped
            : throw new FormatException($"Unsupported database value '{raw}' for enum {typeof(TEnum).Name}.");
    }

    internal static string ToSnakeCase(string pascalCase)
    {
        if (string.IsNullOrEmpty(pascalCase))
        {
            return pascalCase;
        }

        var builder = new StringBuilder(pascalCase.Length + 4);
        for (var i = 0; i < pascalCase.Length; i++)
        {
            var ch = pascalCase[i];
            if (char.IsUpper(ch))
            {
                if (i > 0)
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(ch));
            }
            else
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}
