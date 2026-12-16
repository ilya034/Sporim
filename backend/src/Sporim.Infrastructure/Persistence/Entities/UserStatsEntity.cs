using Sporim.Domain.Analytics;

namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class UserStatsEntity
{
    public Guid UserId { get; set; }
    public int TotalPredictions { get; set; }
    public int ResolvedPredictions { get; set; }
    public int WinsCount { get; set; }
    public decimal WinRate { get; set; }
    public decimal? BrierScore { get; set; }
    public int CurrentStreak { get; set; }
    public int MaxStreak { get; set; }
    public PlayerRank Rank { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }

    public UserEntity? User { get; set; }
}
