using Sporim.Domain.Events.Enums;

namespace Sporim.Application.Features.Events;

internal static class EventEnumParser
{
    public static bool TryParseCategory(string? raw, out EventCategory category)
    {
        switch (raw?.Trim().ToLowerInvariant())
        {
            case "esports":
                category = EventCategory.Esports;
                return true;
            case "pop_culture":
            case "popculture":
                category = EventCategory.PopCulture;
                return true;
            case "streamers":
                category = EventCategory.Streamers;
                return true;
            case "macro":
                category = EventCategory.Macro;
                return true;
            case "student_ugc":
            case "studentugc":
                category = EventCategory.StudentUgc;
                return true;
            default:
                category = default;
                return false;
        }
    }

    public static bool TryParseStatus(string? raw, out EventStatus status)
    {
        switch (raw?.Trim().ToLowerInvariant())
        {
            case "draft":
                status = EventStatus.Draft;
                return true;
            case "on_moderation":
            case "onmoderation":
                status = EventStatus.OnModeration;
                return true;
            case "open":
                status = EventStatus.Open;
                return true;
            case "awaiting_result":
            case "awaitingresult":
                status = EventStatus.AwaitingResult;
                return true;
            case "resolved":
                status = EventStatus.Resolved;
                return true;
            case "rejected":
                status = EventStatus.Rejected;
                return true;
            case "canceled":
                status = EventStatus.Canceled;
                return true;
            default:
                status = default;
                return false;
        }
    }
}
