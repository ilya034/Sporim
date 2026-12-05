using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.Events.ValueObjects;

public sealed record EventSchedule
{
    private EventSchedule(DateTimeOffset eventDateUtc, DateTimeOffset acceptUntilUtc)
    {
        EventDateUtc = eventDateUtc.ToUniversalTime();
        AcceptUntilUtc = acceptUntilUtc.ToUniversalTime();
    }

    public DateTimeOffset EventDateUtc { get; }
    public DateTimeOffset AcceptUntilUtc { get; }

    public static Result<EventSchedule> Create(DateTimeOffset eventDateUtc, DateTimeOffset acceptUntilUtc)
    {
        if (eventDateUtc == default)
        {
            return Result<EventSchedule>.Failure(DomainError.Validation(
                "eventDate",
                "Дата события обязательна."));
        }

        if (acceptUntilUtc == default)
        {
            return Result<EventSchedule>.Failure(DomainError.Validation(
                "acceptUntil",
                "Дедлайн приёма прогнозов обязателен."));
        }

        if (acceptUntilUtc > eventDateUtc)
        {
            return Result<EventSchedule>.Failure(DomainError.Validation(
                "acceptUntil",
                "Дедлайн приёма прогнозов (acceptUntil) не может быть позже даты события (eventDate)."));
        }

        return Result<EventSchedule>.Success(new EventSchedule(eventDateUtc, acceptUntilUtc));
    }
}
