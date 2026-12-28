using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetPublicUserProfile;

public sealed record GetPublicUserProfileQuery(
    string Username,
    bool PortfolioMode = false) : IQuery<UserProfileReadModel>;
