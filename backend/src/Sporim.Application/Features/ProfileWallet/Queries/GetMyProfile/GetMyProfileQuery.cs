using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetMyProfile;

public sealed record GetMyProfileQuery : IQuery<UserProfileReadModel>;
