using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetMyProfile;

public sealed class GetMyProfileQueryHandler(
    ICurrentUserContext currentUserContext,
    IUserProfileReadRepository userProfileReadRepository)
    : IQueryHandler<GetMyProfileQuery, UserProfileReadModel>
{
    public async Task<Result<UserProfileReadModel>> HandleAsync(
        GetMyProfileQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<UserProfileReadModel>.Failure(
                DomainError.Unauthorized("Требуется авторизация."));
        }

        var profile = await userProfileReadRepository.GetProfileByUserIdAsync(
            currentUserContext.UserId.Value,
            cancellationToken);

        return profile is null
            ? Result<UserProfileReadModel>.Failure(DomainError.Unauthorized("Профиль пользователя не найден."))
            : Result<UserProfileReadModel>.Success(profile);
    }
}
