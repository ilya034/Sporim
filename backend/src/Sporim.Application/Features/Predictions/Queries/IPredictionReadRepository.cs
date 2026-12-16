using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.Predictions.Queries;

public interface IPredictionReadRepository
{
    Task<IReadOnlyList<UserPredictionHistoryItemReadModel>> ListByUserAsync(
        UserId userId,
        EventStatus? status,
        EventCategory? category,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);
}
