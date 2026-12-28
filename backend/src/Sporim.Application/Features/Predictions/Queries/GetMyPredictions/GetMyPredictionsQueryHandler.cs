using FluentValidation;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Predictions.Queries.GetMyPredictions;

public sealed class GetMyPredictionsQueryHandler(
    IValidator<GetMyPredictionsQuery> validator,
    ICurrentUserContext currentUserContext,
    IPredictionReadRepository predictionReadRepository,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetMyPredictionsQuery, IReadOnlyList<UserPredictionHistoryItemReadModel>>
{
    public async Task<Result<IReadOnlyList<UserPredictionHistoryItemReadModel>>> HandleAsync(
        GetMyPredictionsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<IReadOnlyList<UserPredictionHistoryItemReadModel>>.Failure(
                DomainError.Unauthorized("Требуется авторизация для просмотра портфеля прогнозов."));
        }

        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<IReadOnlyList<UserPredictionHistoryItemReadModel>>();
        }

        EventStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status) && EventEnumParser.TryParseStatus(query.Status, out var parsedStatus))
        {
            status = parsedStatus;
        }

        EventCategory? category = null;
        if (!string.IsNullOrWhiteSpace(query.Category) && EventEnumParser.TryParseCategory(query.Category, out var parsedCategory))
        {
            category = parsedCategory;
        }

        var items = await predictionReadRepository.ListByUserAsync(
            currentUserContext.UserId.Value,
            status,
            category,
            dateTimeProvider.UtcNow,
            cancellationToken);

        return Result<IReadOnlyList<UserPredictionHistoryItemReadModel>>.Success(items);
    }
}
