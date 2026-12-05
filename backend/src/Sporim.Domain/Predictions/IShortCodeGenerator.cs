using Sporim.Domain.Predictions.ValueObjects;

namespace Sporim.Domain.Predictions;

public interface IShortCodeGenerator
{
    ShortCode Generate();
}
