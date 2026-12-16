namespace Sporim.Infrastructure.Persistence.Entities;

public sealed class EventResolutionEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid WinningOutcomeId { get; set; }
    public string FactSummary { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public Guid ResolvedBy { get; set; }
    public DateTimeOffset ResolvedAtUtc { get; set; }

    public EventEntity? Event { get; set; }
    public EventOutcomeEntity? WinningOutcome { get; set; }
    public UserEntity? Resolver { get; set; }
}
