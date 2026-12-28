using Sporim.Api.Common;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Application.Features.Proofs.Queries.GetPublicProof;

namespace Sporim.Api.Endpoints;

public static class ProofsEndpoints
{
    public static IEndpointRouteBuilder MapProofsEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").WithTags("Proofs");

        api.MapGet("/proofs/{shortCode}", async (
            string shortCode,
            IQueryHandler<GetPublicProofQuery, PublicProofReadModel> handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetPublicProofQuery(shortCode), cancellationToken);
            return result.ToHttpResult(value => value.ToDto());
        })
        .AllowAnonymous()
        .WithSummary("Получить данные публичной пруф-страницы прогноза (/p/{shortCode})");

        return app;
    }
}
