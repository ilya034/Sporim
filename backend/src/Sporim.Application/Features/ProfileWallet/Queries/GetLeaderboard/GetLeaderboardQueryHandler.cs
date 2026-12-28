using FluentValidation;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.Events;
using Sporim.Domain.Events.Enums;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetLeaderboard;

public sealed class GetLeaderboardQueryHandler(
    IValidator<GetLeaderboardQuery> validator,
    ILeaderboardReadRepository leaderboardReadRepository)
    : IQueryHandler<GetLeaderboardQuery, IReadOnlyList<LeaderboardEntryReadModel>>
{
    public async Task<Result<IReadOnlyList<LeaderboardEntryReadModel>>> HandleAsync(
        GetLeaderboardQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var validation = await validator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<IReadOnlyList<LeaderboardEntryReadModel>>();
        }

        EventCategory? category = null;
        if (!string.IsNullOrWhiteSpace(query.Category) &&
            EventEnumParser.TryParseCategory(query.Category, out var parsedCategory))
        {
            category = parsedCategory;
        }

        var limit = query.Limit ?? GetLeaderboardQueryValidator.DefaultLimit;
        var entries = await leaderboardReadRepository.GetLeaderboardAsync(
            category,
            limit,
            cancellationToken);

        return Result<IReadOnlyList<LeaderboardEntryReadModel>>.Success(entries);
    }
}
