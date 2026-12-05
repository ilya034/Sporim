using Sporim.Domain.Analytics.ValueObjects;

namespace Sporim.Domain.Analytics.Policies;

public sealed class DefaultRankPolicy : IRankPolicy
{
    public PlayerRank Evaluate(int resolvedPredictions, WinRate winRate)
    {
        if (resolvedPredictions >= 25 && winRate.Value >= 70.00m)
        {
            return PlayerRank.Oracle;
        }

        if (resolvedPredictions >= 15 && winRate.Value >= 60.00m)
        {
            return PlayerRank.Strategist;
        }

        if (resolvedPredictions >= 5)
        {
            return PlayerRank.Analyst;
        }

        return PlayerRank.Novice;
    }
}
