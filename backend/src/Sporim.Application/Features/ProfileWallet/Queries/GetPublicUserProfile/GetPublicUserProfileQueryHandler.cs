using Sporim.Application.Abstractions.Messaging;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetPublicUserProfile;

public sealed class GetPublicUserProfileQueryHandler(
    IUserProfileReadRepository userProfileReadRepository)
    : IQueryHandler<GetPublicUserProfileQuery, UserProfileReadModel>
{
    public async Task<Result<UserProfileReadModel>> HandleAsync(
        GetPublicUserProfileQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (string.IsNullOrWhiteSpace(query.Username))
        {
            return Result<UserProfileReadModel>.Failure(DomainError.UserNotFound());
        }

        var trimmedUsername = query.Username.Trim();
        var profile = await userProfileReadRepository.GetPublicProfileByUsernameAsync(
            trimmedUsername,
            query.PortfolioMode,
            cancellationToken);

        return profile is null
            ? Result<UserProfileReadModel>.Failure(
                DomainError.UserNotFound($"Пользователь «{trimmedUsername}» не найден."))
            : Result<UserProfileReadModel>.Success(profile);
    }
}
