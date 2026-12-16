namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class PredictionEntity
{
    public Guid Id { get; set; }
    public string ShortCode { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid EventId { get; set; }
    public Guid OutcomeId { get; set; }
    public long StakeAmount { get; set; }
    public decimal Coefficient { get; set; } = 1.8m;
    public short? EstimatedProbability { get; set; }
    public string? ThesisText { get; set; }
    public Guid IdempotencyKey { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? CanceledAtUtc { get; set; }

    public UserEntity? User { get; set; }
    public EventEntity? Event { get; set; }
    public EventOutcomeEntity? Outcome { get; set; }
    public PredictionSettlementEntity? Settlement { get; set; }
    public ProofMediaMetadataEntity? ProofMedia { get; set; }
}
