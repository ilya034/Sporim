namespace Sporim.Application.Features.Events.Queries;

public sealed record CancellationQuoteReadModel(
    decimal Coefficient,
    int DeductionPercent,
    long RefundAmount);
