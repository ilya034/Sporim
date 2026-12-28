using Sporim.Domain.Primitives;
using Sporim.Infrastructure.Persistence;

namespace Sporim.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", async (
            SporimDbContext dbContext,
            IDateTimeProvider dateTimeProvider,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var timestamp = dateTimeProvider.UtcNow;
            try
            {
                var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
                if (canConnect)
                {
                    return Results.Ok(new
                    {
                        status = "healthy",
                        database = "connected",
                        timestamp
                    });
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                loggerFactory
                    .CreateLogger("HealthCheck")
                    .LogError(ex, "Health check failed while connecting to PostgreSQL.");
            }

            return Results.Json(
                new
                {
                    status = "unhealthy",
                    database = "unavailable",
                    timestamp
                },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        })
        .AllowAnonymous()
        .WithTags("Health")
        .WithSummary("Проверка состояния сервиса и подключения к PostgreSQL");

        return app;
    }
}
