namespace Sporim.Domain.Primitives;

public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
