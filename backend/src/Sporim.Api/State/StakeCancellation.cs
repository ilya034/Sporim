using Sporim.Api.Contracts;

namespace Sporim.Api.State;

public static class StakeCancellation
{
    public const decimal DefaultCoefficient = 1.8m;

    public static CancellationQuoteDto Quote(long stake, decimal coefficient)
    {
        var deductionPercent = coefficient switch
        {
            <= 1.5m => 20,
            < 2m => 30,
            _ => 50
        };

        var refund = (long)decimal.Floor(stake * (100 - deductionPercent) / 100m);
        return new CancellationQuoteDto(coefficient, deductionPercent, refund);
    }
}
