using Sporim.Api.Contracts;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.IdentityWallet.Enums;

namespace Sporim.Api.Common;

public static class ApiContractMappers
{
    public static UserProfileDto ToDto(this UserProfileReadModel model)
    {
        return new UserProfileDto(
            Id: model.Id.Value,
            Username: model.Username,
            DisplayName: model.DisplayName,
            AvatarUrl: model.AvatarUrl,
            Role: model.Role.ToApiRole(),
            Balance: model.Balance,
            Stats: model.Stats.ToDto(),
            CreatedAt: model.CreatedAtUtc);
    }

    public static UserStatsDto ToDto(this UserStatsReadModel model)
    {
        return new UserStatsDto(
            TotalPredictions: model.TotalPredictions,
            ResolvedPredictions: model.ResolvedPredictions,
            WinsCount: model.WinsCount,
            WinRate: (double)model.WinRate,
            BrierScore: model.BrierScore.HasValue ? (double)model.BrierScore.Value : null,
            CurrentStreak: model.CurrentStreak,
            MaxStreak: model.MaxStreak,
            RankCode: model.Rank.ToCode());
    }

    public static Role ToApiRole(this UserRole role)
    {
        return role switch
        {
            UserRole.Moderator => Role.Moderator,
            UserRole.Admin => Role.Admin,
            _ => Role.User
        };
    }
}
