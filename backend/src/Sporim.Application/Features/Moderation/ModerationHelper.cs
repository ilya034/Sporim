using Sporim.Application.Abstractions.Security;
using Sporim.Domain.Events.ValueObjects;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Moderation;

public sealed record DraftOutcomeInputModel(
    string Code,
    string Title,
    int SortOrder);

internal static class ModerationHelper
{
    public static async Task<Result<User>> RequireModeratorAsync(
        ICurrentUserContext currentUserContext,
        IUserRepository userRepository,
        CancellationToken cancellationToken)
    {
        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<User>.Failure(DomainError.Unauthorized("Требуется авторизация."));
        }

        var actor = await userRepository.GetByIdAsync(currentUserContext.UserId.Value, cancellationToken);
        if (actor is null)
        {
            return Result<User>.Failure(DomainError.Unauthorized("Пользователь не найден."));
        }

        if (!actor.HasModerationRights())
        {
            return Result<User>.Failure(DomainError.Forbidden(
                "Выполнять модераторские операции с событиями могут только модераторы и администраторы."));
        }

        return Result<User>.Success(actor);
    }

    public static Result<IReadOnlyList<OutcomeDraft>> BuildOutcomeDrafts(
        IReadOnlyCollection<DraftOutcomeInputModel> inputs)
    {
        var drafts = new List<OutcomeDraft>(inputs.Count);
        foreach (var item in inputs)
        {
            var codeResult = OutcomeCode.Create(item.Code);
            if (codeResult.IsFailure)
            {
                return Result<IReadOnlyList<OutcomeDraft>>.Failure(codeResult.Error!);
            }

            if (item.SortOrder is < 1 or > short.MaxValue)
            {
                return Result<IReadOnlyList<OutcomeDraft>>.Failure(DomainError.Validation(
                    "outcomes",
                    "Порядок сортировки исхода должен быть не меньше 1."));
            }

            var draftResult = OutcomeDraft.Create(codeResult.Value, item.Title, (short)item.SortOrder);
            if (draftResult.IsFailure)
            {
                return Result<IReadOnlyList<OutcomeDraft>>.Failure(draftResult.Error!);
            }

            drafts.Add(draftResult.Value);
        }

        return Result<IReadOnlyList<OutcomeDraft>>.Success(drafts);
    }
}
