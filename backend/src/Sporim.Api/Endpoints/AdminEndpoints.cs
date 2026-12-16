using Microsoft.AspNetCore.Mvc;
using Sporim.Api.Common;
using Sporim.Api.Contracts;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Events.Queries;
using Sporim.Application.Features.Moderation;
using Sporim.Application.Features.Moderation.Commands.CreateDraftEvent;
using Sporim.Application.Features.Moderation.Commands.DeleteDraftEvent;
using Sporim.Application.Features.Moderation.Commands.ResolveEvent;
using Sporim.Application.Features.Moderation.Commands.UpdateDraftEvent;
using Sporim.Application.Features.Moderation.Queries.GetAdminEvents;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using DomainEventId = Sporim.Domain.Primitives.Ids.EventId;

namespace Sporim.Api.Endpoints;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/api/v1/admin/events")
            .WithTags("Admin & Moderation")
            .RequireAuthorization("ModeratorOrAdmin");

        admin.MapGet("", async (
            [FromQuery] string? status,
            IQueryHandler<GetAdminEventsQuery, IReadOnlyList<EventDetailsReadModel>> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetAdminEventsQuery(status), cancellationToken);
            return result.ToHttpResult(items => items.Select(i => i.ToDto()).ToList());
        })
        .WithSummary("[CRUD: Read] Получить список черновиков и событий на модерации");

        admin.MapPost("", async (
            [FromBody] DraftEventRequest? request,
            ICommandHandler<CreateDraftEventCommand, EventDetailsReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            if (request is null)
            {
                return DomainError.Validation("Тело запроса черновика обязательно.").ToHttpResult();
            }

            var outcomes = request.Outcomes?
                .Select(o => new DraftOutcomeInputModel(o.Code, o.Title, o.SortOrder))
                .ToList() ?? [];

            var result = await handler.HandleAsync(
                new CreateDraftEventCommand(
                    Title: request.Title,
                    Slug: request.Slug,
                    Category: request.Category.ToDomainCategory(),
                    Description: request.Description,
                    ResolutionRules: request.ResolutionRules,
                    EventDate: request.EventDate,
                    AcceptUntil: request.AcceptUntil,
                    Outcomes: outcomes),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto(), StatusCodes.Status201Created);
        })
        .WithSummary("[CRUD: Create] Создать новый черновик события в разделе модератора");

        admin.MapPatch("/{eventId}", async (
            string eventId,
            [FromBody] PatchDraftEventRequest? request,
            ICommandHandler<UpdateDraftEventCommand, EventDetailsReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(eventId, out var parsedEventId))
            {
                return DomainError.EventNotFound().ToHttpResult();
            }

            if (request is null)
            {
                return DomainError.Validation("Тело запроса обязательно.").ToHttpResult();
            }

            var outcomes = request.Outcomes?
                .Select(o => new DraftOutcomeInputModel(o.Code, o.Title, o.SortOrder))
                .ToList();

            var result = await handler.HandleAsync(
                new UpdateDraftEventCommand(
                    EventId: new DomainEventId(parsedEventId),
                    Title: request.Title,
                    Category: request.Category?.ToDomainCategory(),
                    Description: request.Description,
                    ResolutionRules: request.ResolutionRules,
                    EventDate: request.EventDate,
                    AcceptUntil: request.AcceptUntil,
                    Status: request.Status?.ToDomainStatus(),
                    Outcomes: outcomes),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto());
        })
        .WithSummary("[CRUD: Update] Изменить черновик события или опубликовать его");

        admin.MapDelete("/{eventId}", async (
            string eventId,
            ICommandHandler<DeleteDraftEventCommand> handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(eventId, out var parsedEventId))
            {
                return DomainError.EventNotFound().ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new DeleteDraftEventCommand(new DomainEventId(parsedEventId)),
                cancellationToken);

            return result.ToNoContentHttpResult();
        })
        .WithSummary("[CRUD: Delete] Удалить черновик события");

        admin.MapPost("/{eventId}/resolve", async (
            string eventId,
            [FromBody] ResolveEventRequest? request,
            ICommandHandler<ResolveEventCommand, EventDetailsReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(eventId, out var parsedEventId))
            {
                return DomainError.EventNotFound().ToHttpResult();
            }

            if (request is null)
            {
                return DomainError.Validation("Тело запроса резолюции обязательно.").ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new ResolveEventCommand(
                    EventId: new DomainEventId(parsedEventId),
                    WinningOutcomeId: new OutcomeId(request.WinningOutcomeId),
                    FactSummary: request.FactSummary,
                    SourceUrl: request.SourceUrl),
                cancellationToken);

            return result.ToHttpResult(value => value.ToDto());
        })
        .WithSummary("Зафиксировать официальный исход события, описание факта и источник (Settlement)");

        return app;
    }
}
