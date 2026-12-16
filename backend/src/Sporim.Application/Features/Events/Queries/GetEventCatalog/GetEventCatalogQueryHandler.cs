using FluentValidation;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Pagination;
using Sporim.Application.Common.Validation;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Events.Queries.GetEventCatalog;

public sealed class GetEventCatalogQueryHandler(
    IValidator<GetEventCatalogQuery> validator,
    IEventReadRepository eventReadRepository,
    ICurrentUserContext currentUserContext,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetEventCatalogQuery, PagedResult<EventCardReadModel>>
{
    public async Task<Result<PagedResult<EventCardReadModel>>> HandleAsync(
        GetEventCatalogQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<PagedResult<EventCardReadModel>>();
        }

        EventCategory? category = null;
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            if (!EventEnumParser.TryParseCategory(query.Category, out var parsedCategory))
            {
                return Result<PagedResult<EventCardReadModel>>.Failure(DomainError.Validation(
                    "category",
                    "Указана неизвестная категория события."));
            }

            category = parsedCategory;
        }

        EventStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!EventEnumParser.TryParseStatus(query.Status, out var parsedStatus))
            {
                return Result<PagedResult<EventCardReadModel>>.Failure(DomainError.Validation(
                    "status",
                    "Указан неизвестный статус события."));
            }

            status = parsedStatus;
        }

        var filter = new EventCatalogFilter(
            Search: string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            Category: category,
            OnlyActive: query.OnlyActive,
            Status: status,
            Pagination: new PaginationParameters(query.Page, query.PageSize));

        var result = await eventReadRepository.GetCatalogAsync(
            filter,
            currentUserContext.UserId,
            dateTimeProvider.UtcNow,
            cancellationToken);

        return Result<PagedResult<EventCardReadModel>>.Success(result);
    }
}
