namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class PredictionSettlementEntity
{
    public Guid PredictionId { get; set; }
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public bool IsWin { get; set; }
    public long PayoutAmount { get; set; }
    public DateTimeOffset SettledAtUtc { get; set; }
    public bool IsPoolReturn { get; set; }

    public PredictionEntity? Prediction { get; set; }
    public EventEntity? Event { get; set; }
    public UserEntity? User { get; set; }
}
