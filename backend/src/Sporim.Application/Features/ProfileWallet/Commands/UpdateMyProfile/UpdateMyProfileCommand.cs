using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.ProfileWallet.Queries;

namespace Sporim.Application.Features.ProfileWallet.Commands.UpdateMyProfile;

public sealed record UpdateMyProfileCommand(
    string? DisplayName = null,
    string? Email = null,
    bool? NotificationsEnabled = null,
    bool ClearEmail = false) : ICommand<UserProfileReadModel>;
