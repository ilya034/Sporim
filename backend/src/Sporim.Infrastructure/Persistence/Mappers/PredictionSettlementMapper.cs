using Sporim.Domain.Resolution;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class PredictionSettlementMapper
{
    public static PredictionSettlementEntity ToEntity(PredictionSettlement settlement)
    {
        return new PredictionSettlementEntity
        {
            PredictionId = settlement.PredictionId.Value,
            EventId = settlement.EventId.Value,
            UserId = settlement.UserId.Value,
            IsWin = settlement.IsWin,
            PayoutAmount = settlement.PayoutAmount.Value,
            SettledAtUtc = settlement.SettledAtUtc,
            IsPoolReturn = settlement.IsPoolReturn
        };
    }
}
