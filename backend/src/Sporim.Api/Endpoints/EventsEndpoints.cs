using Microsoft.AspNetCore.Mvc;
using Sporim.Api.Common;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Common.Pagination;
using Sporim.Application.Features.Events.Queries;
using Sporim.Application.Features.Events.Queries.GetEventCatalog;
using Sporim.Application.Features.Events.Queries.GetEventDetails;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using DomainEventId = Sporim.Domain.Primitives.Ids.EventId;

namespace Sporim.Api.Endpoints;

public static class EventsEndpoints
{
    public static IEndpointRouteBuilder MapEventsEndpoints(this IEndpointRouteBuilder app)
    {
        var events = app.MapGroup("/api/v1/events").WithTags("Events");

        events.MapGet("", async (
            [FromQuery] string? search,
            [FromQuery] string? category,
            [FromQuery] bool? onlyActive,
            [FromQuery] string? status,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            IQueryHandler<GetEventCatalogQuery, PagedResult<EventCardReadModel>> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetEventCatalogQuery(
                    Search: search,
                    Category: category,
                    OnlyActive: onlyActive ?? false,
                    Status: status,
                    Page: page ?? PaginationParameters.DefaultPage,
                    PageSize: pageSize ?? PaginationParameters.DefaultPageSize),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto());
        })
        .AllowAnonymous()
        .WithSummary("Загрузить ленту событий с учётом поиска, категории и фильтра активности");

        events.MapGet("/{eventId}", async (
            string eventId,
            IQueryHandler<GetEventDetailsQuery, EventDetailsReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(eventId, out var parsedEventId))
            {
                return DomainError.EventNotFound().ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new GetEventDetailsQuery(new DomainEventId(parsedEventId)),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto());
        })
        .AllowAnonymous()
        .WithSummary("Загрузить полную карточку события с исходами, дедлайном, статусом и фактом");

        return app;
    }
}
