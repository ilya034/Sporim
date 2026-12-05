namespace Sporim.Domain.Analytics;

public static class PlayerRankExtensions
{
    public static string ToCode(this PlayerRank rank)
    {
        return rank switch
        {
            PlayerRank.Novice => "novice",
            PlayerRank.Analyst => "analyst",
            PlayerRank.Strategist => "strategist",
            PlayerRank.Oracle => "oracle",
            _ => "novice"
        };
    }
}
