using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Features.ProfileWallet.Queries;

public interface IUserProfileReadRepository
{
    Task<UserProfileReadModel?> GetProfileByUserIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task<UserProfileReadModel?> GetPublicProfileByUsernameAsync(
        string username,
        bool portfolioMode = false,
        CancellationToken cancellationToken = default);
}
