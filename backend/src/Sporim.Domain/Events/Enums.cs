namespace Sporim.Domain.Events;

public enum EventCategory
{
    Esports,
    PopCulture,
    Streamers,
    Macro,
    StudentUgc
}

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
