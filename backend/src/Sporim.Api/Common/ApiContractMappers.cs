using Sporim.Api.Contracts;
using Sporim.Application.Common.Pagination;
using Sporim.Application.Features.Events.Queries;
using Sporim.Application.Features.Predictions.Queries;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Application.Features.Proofs.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.IdentityWallet.Enums;
using DomainEventCategory = Sporim.Domain.Events.Enums.EventCategory;
using DomainEventStatus = Sporim.Domain.Events.Enums.EventStatus;
using DomainLedgerReason = Sporim.Domain.IdentityWallet.Enums.LedgerReason;
using DomainLedgerReferenceType = Sporim.Domain.IdentityWallet.Enums.LedgerReferenceType;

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
            CreatedAt: model.CreatedAtUtc,
            Email: model.Email,
            NotificationsEnabled: model.NotificationsEnabled);
    }

    public static PublicProofDto ToDto(this PublicProofReadModel model)
    {
        return new PublicProofDto(
            ShortCode: model.ShortCode,
            Author: model.Author.ToDto(),
            Event: model.Event.ToDto(),
            OutcomeTitle: model.OutcomeTitle,
            StakeAmount: model.StakeAmount,
            EstimatedProbability: model.EstimatedProbability,
            ThesisText: model.ThesisText,
            CreatedAt: model.CreatedAtUtc,
            OgImageUrl: model.OgImageUrl,
            Resolution: model.Resolution?.ToDto(),
            IsWin: model.IsWin,
            CanceledAt: model.CanceledAtUtc);
    }

    public static ProofAuthorDto ToDto(this ProofAuthorReadModel model)
    {
        return new ProofAuthorDto(
            Username: model.Username,
            DisplayName: model.DisplayName,
            AvatarUrl: model.AvatarUrl,
            RankCode: model.Rank.ToCode(),
            WinRate: (double)model.WinRate);
    }

    public static ProofEventDto ToDto(this ProofEventReadModel model)
    {
        return new ProofEventDto(
            Id: model.Id.Value,
            Slug: model.Slug,
            Title: model.Title,
            Category: model.Category.ToApiCategory(),
            Status: model.EffectiveStatus.ToApiStatus(),
            EventDate: model.EventDateUtc);
    }

    public static LeaderboardItemDto ToDto(this LeaderboardEntryReadModel model)
    {
        return new LeaderboardItemDto(
            RankPosition: model.RankPosition,
            Username: model.Username,
            DisplayName: model.DisplayName,
            AvatarUrl: model.AvatarUrl,
            WinRate: (double)model.WinRate,
            WinsCount: model.WinsCount,
            TotalResolved: model.TotalResolved,
            RankCode: model.Rank.ToCode());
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

    public static EventCatalogResponse ToDto(this PagedResult<EventCardReadModel> paged)
    {
        return new EventCatalogResponse(
            Items: paged.Items.Select(ToDto).ToList(),
            Total: paged.Total,
            Page: paged.Page,
            PageSize: paged.PageSize);
    }

    public static EventCardItemDto ToDto(this EventCardReadModel model)
    {
        return new EventCardItemDto(
            Id: model.Id.Value,
            Slug: model.Slug,
            Category: model.Category.ToApiCategory(),
            Title: model.Title,
            DescriptionSnippet: model.DescriptionSnippet,
            Status: model.EffectiveStatus.ToApiStatus(),
            EventDate: model.EventDateUtc,
            AcceptUntil: model.AcceptUntilUtc,
            ParticipantsCount: model.ParticipantsCount,
            Outcomes: model.Outcomes.Select(ToDto).ToList(),
            MyPrediction: model.MyPrediction?.ToDto());
    }

    public static EventDetailsDto ToDto(this EventDetailsReadModel model)
    {
        return new EventDetailsDto(
            Id: model.Id.Value,
            Slug: model.Slug,
            Category: model.Category.ToApiCategory(),
            Title: model.Title,
            DescriptionSnippet: BuildDescriptionSnippet(model.Description),
            Status: model.EffectiveStatus.ToApiStatus(),
            EventDate: model.EventDateUtc,
            AcceptUntil: model.AcceptUntilUtc,
            ParticipantsCount: model.ParticipantsCount,
            Outcomes: model.Outcomes.Select(ToDto).ToList(),
            MyPrediction: model.MyPrediction?.ToDto(),
            Description: model.Description,
            ResolutionRules: model.ResolutionRules,
            Resolution: model.Resolution?.ToDto(),
            MyPredictions: model.MyPredictions.Count > 0
                ? model.MyPredictions.Select(ToDto).ToList()
                : null);
    }

    public static OutcomeDto ToDto(this OutcomeReadModel model)
    {
        return new OutcomeDto(
            Id: model.Id.Value,
            Code: model.Code,
            Title: model.Title,
            SortOrder: model.SortOrder,
            ConsensusPercent: model.ConsensusPercent,
            Coefficient: model.Coefficient);
    }

    public static ResolutionDto ToDto(this ResolutionReadModel model)
    {
        return new ResolutionDto(
            WinningOutcomeId: model.WinningOutcomeId.Value,
            FactSummary: model.FactSummary,
            SourceUrl: model.SourceUrl,
            ResolvedAt: model.ResolvedAtUtc);
    }

    public static UserPredictionSummaryDto ToDto(this UserPredictionSummaryReadModel model)
    {
        return new UserPredictionSummaryDto(
            Id: model.Id.Value,
            ShortCode: model.ShortCode,
            ProofUrl: model.ProofUrl,
            OutcomeId: model.OutcomeId.Value,
            OutcomeTitle: model.OutcomeTitle,
            StakeAmount: model.StakeAmount,
            EstimatedProbability: model.EstimatedProbability,
            ThesisText: model.ThesisText,
            CreatedAt: model.CreatedAtUtc,
            IsWin: model.IsWin,
            PayoutAmount: model.PayoutAmount,
            CanceledAt: model.CanceledAtUtc,
            CancellationQuote: model.CancellationQuote is null
                ? null
                : new CancellationQuoteDto(
                    model.CancellationQuote.Coefficient,
                    model.CancellationQuote.DeductionPercent,
                    model.CancellationQuote.RefundAmount),
            Coefficient: model.Coefficient);
    }

    public static MyPredictionItemDto ToDto(this UserPredictionHistoryItemReadModel model)
    {
        return new MyPredictionItemDto(
            Prediction: model.Prediction.ToDto(),
            EventId: model.EventId.Value,
            EventTitle: model.EventTitle,
            EventSlug: model.EventSlug,
            EventCategory: model.EventCategory.ToApiCategory(),
            EventStatus: model.EffectiveEventStatus.ToApiStatus(),
            EventDate: model.EventDateUtc,
            Resolution: model.Resolution?.ToDto());
    }

    public static WalletSummaryDto ToDto(this WalletSummaryReadModel model)
    {
        return new WalletSummaryDto(
            Balance: model.Balance,
            UpdatedAt: model.UpdatedAtUtc,
            Transactions: model.Transactions.Select(ToDto).ToList());
    }

    public static WalletTransactionDto ToDto(this LedgerTransactionReadModel model)
    {
        return new WalletTransactionDto(
            Id: model.Id.Value,
            AmountDelta: model.AmountDelta,
            Reason: model.Reason.ToApiLedgerReason(),
            ReferenceType: model.ReferenceType.ToApiLedgerReferenceType(),
            ReferenceId: model.ReferenceId,
            Description: model.Description,
            CreatedAt: model.CreatedAtUtc);
    }

    public static Contracts.LedgerReason ToApiLedgerReason(this DomainLedgerReason reason)
    {
        return reason switch
        {
            DomainLedgerReason.WelcomeBonus => Contracts.LedgerReason.WelcomeBonus,
            DomainLedgerReason.PredictionStake => Contracts.LedgerReason.PredictionStake,
            DomainLedgerReason.PredictionPayout => Contracts.LedgerReason.PredictionPayout,
            DomainLedgerReason.Refund => Contracts.LedgerReason.Refund,
            _ => Contracts.LedgerReason.Refund
        };
    }

    public static Contracts.LedgerReferenceType ToApiLedgerReferenceType(this DomainLedgerReferenceType referenceType)
    {
        return referenceType switch
        {
            DomainLedgerReferenceType.Event => Contracts.LedgerReferenceType.Event,
            DomainLedgerReferenceType.Prediction => Contracts.LedgerReferenceType.Prediction,
            DomainLedgerReferenceType.System => Contracts.LedgerReferenceType.System,
            _ => Contracts.LedgerReferenceType.System
        };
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

    public static EventCategory ToApiCategory(this DomainEventCategory category)
    {
        return category switch
        {
            DomainEventCategory.Esports => EventCategory.Esports,
            DomainEventCategory.PopCulture => EventCategory.PopCulture,
            DomainEventCategory.Streamers => EventCategory.Streamers,
            DomainEventCategory.Macro => EventCategory.Macro,
            DomainEventCategory.StudentUgc => EventCategory.StudentUgc,
            _ => EventCategory.Esports
        };
    }

    public static DomainEventCategory ToDomainCategory(this EventCategory category)
    {
        return category switch
        {
            EventCategory.Esports => DomainEventCategory.Esports,
            EventCategory.PopCulture => DomainEventCategory.PopCulture,
            EventCategory.Streamers => DomainEventCategory.Streamers,
            EventCategory.Macro => DomainEventCategory.Macro,
            EventCategory.StudentUgc => DomainEventCategory.StudentUgc,
            _ => DomainEventCategory.Esports
        };
    }

    public static EventStatus ToApiStatus(this DomainEventStatus status)
    {
        return status switch
        {
            DomainEventStatus.Draft => EventStatus.Draft,
            DomainEventStatus.OnModeration => EventStatus.OnModeration,
            DomainEventStatus.Open => EventStatus.Open,
            DomainEventStatus.AwaitingResult => EventStatus.AwaitingResult,
            DomainEventStatus.Resolved => EventStatus.Resolved,
            DomainEventStatus.Rejected => EventStatus.Rejected,
            DomainEventStatus.Canceled => EventStatus.Canceled,
            _ => EventStatus.Draft
        };
    }

    public static DomainEventStatus ToDomainStatus(this EventStatus status)
    {
        return status switch
        {
            EventStatus.Draft => DomainEventStatus.Draft,
            EventStatus.OnModeration => DomainEventStatus.OnModeration,
            EventStatus.Open => DomainEventStatus.Open,
            EventStatus.AwaitingResult => DomainEventStatus.AwaitingResult,
            EventStatus.Resolved => DomainEventStatus.Resolved,
            EventStatus.Rejected => DomainEventStatus.Rejected,
            EventStatus.Canceled => DomainEventStatus.Canceled,
            _ => DomainEventStatus.Draft
        };
    }

    private static string BuildDescriptionSnippet(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return string.Empty;
        }

        var trimmed = description.Trim();
        return trimmed.Length <= 160 ? trimmed : $"{trimmed[..157].TrimEnd()}...";
    }
}
