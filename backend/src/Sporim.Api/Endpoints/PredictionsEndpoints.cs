using Microsoft.AspNetCore.Mvc;
using Sporim.Api.Common;
using Sporim.Api.Contracts;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Predictions.Commands.CancelPrediction;
using Sporim.Application.Features.Predictions.Commands.CreatePrediction;
using Sporim.Application.Features.Predictions.Queries;
using Sporim.Application.Features.Predictions.Queries.GetMyPredictions;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;
using DomainEventId = Sporim.Domain.Primitives.Ids.EventId;

namespace Sporim.Api.Endpoints;

public static class PredictionsEndpoints
{
    public static IEndpointRouteBuilder MapPredictionsEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").WithTags("Predictions");

        api.MapPost("/events/{eventId}/predictions", async (
            string eventId,
            HttpContext httpContext,
            [FromBody] CreatePredictionRequest? request,
            ICommandHandler<CreatePredictionCommand, CreatePredictionResult> handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(eventId, out var parsedEventId))
            {
                return DomainError.EventNotFound().ToHttpResult();
            }

            if (request is null)
            {
                return DomainError.Validation("Тело запроса прогноза обязательно.").ToHttpResult();
            }

            var idempotencyKeyRaw = httpContext.Request.Headers["Idempotency-Key"].FirstOrDefault();

            var result = await handler.HandleAsync(
                new CreatePredictionCommand(
                    EventId: new DomainEventId(parsedEventId),
                    OutcomeId: new OutcomeId(request.OutcomeId),
                    Stake: request.Stake,
                    Thesis: request.Thesis,
                    EstimatedProbability: request.EstimatedProbability,
                    ExpectedCoefficient: request.ExpectedCoefficient,
                    IdempotencyKeyRaw: idempotencyKeyRaw),
                cancellationToken);

            if (result.IsFailure)
            {
                return result.Error!.ToHttpResult();
            }

            var statusCode = result.Value.IsDuplicateReplay
                ? StatusCodes.Status200OK
                : StatusCodes.Status201Created;

            return Results.Json(
                new CreatePredictionResponse(
                    Prediction: result.Value.Prediction.ToDto(),
                    UpdatedBalance: result.Value.UpdatedBalance,
                    IsDuplicateReplay: result.Value.IsDuplicateReplay),
                statusCode: statusCode);
        })
        .RequireAuthorization()
        .RequireRateLimiting("predictions")
        .WithSummary("Отправить подтверждённый прогноз на событие (с поддержкой Idempotency-Key)");

        api.MapPost("/predictions/{predictionId}/cancel", async (
            string predictionId,
            ICommandHandler<CancelPredictionCommand, CancelPredictionResult> handler,
            CancellationToken cancellationToken) =>
        {
            if (!Guid.TryParse(predictionId, out var parsedPredictionId))
            {
                return DomainError.PredictionNotFound().ToHttpResult();
            }

            var result = await handler.HandleAsync(
                new CancelPredictionCommand(new PredictionId(parsedPredictionId)),
                cancellationToken);

            return result.ToHttpResult(value => new CancelPredictionResponse(
                Prediction: value.Prediction.ToDto(),
                UpdatedBalance: value.UpdatedBalance));
        })
        .RequireAuthorization()
        .WithSummary("Отменить свою ставку с частичным возвратом игровых баллов");

        api.MapGet("/predictions/my", async (
            [FromQuery] string? status,
            [FromQuery] string? category,
            IQueryHandler<GetMyPredictionsQuery, IReadOnlyList<UserPredictionHistoryItemReadModel>> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new GetMyPredictionsQuery(Status: status, Category: category),
                cancellationToken);

            return result.ToHttpResult(items => items.Select(item => item.ToDto()).ToList());
        })
        .RequireAuthorization()
        .WithSummary("Получить историю прогнозов текущего игрока (Портфель / Мои прогнозы)");

        return app;
    }
}
