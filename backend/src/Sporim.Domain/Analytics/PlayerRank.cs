namespace Sporim.Domain.Analytics;

public enum PlayerRank
{
    Novice,
    Analyst,
    Strategist,
    Oracle
}

public static class PlayerRankExtensions
{
    public static string ToCode(this PlayerRank rank) => rank switch
    {
        PlayerRank.Novice => "novice",
        PlayerRank.Analyst => "analyst",
        PlayerRank.Strategist => "strategist",
        PlayerRank.Oracle => "oracle",
        _ => "novice"
    };
}
