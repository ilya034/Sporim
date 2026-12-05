using Sporim.Domain.Analytics.ValueObjects;

namespace Sporim.Domain.Analytics.Policies;

public interface IRankPolicy
{
    PlayerRank Evaluate(int resolvedPredictions, WinRate winRate);
}
