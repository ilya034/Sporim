namespace Sporim.Domain.Events.Enums;

public enum EventStatus
{
    Draft,
    OnModeration,
    Open,
    AwaitingResult,
    Resolved,
    Rejected,
    Canceled
}
