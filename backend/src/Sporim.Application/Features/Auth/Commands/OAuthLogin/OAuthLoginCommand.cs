using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.ProfileWallet.Queries;

namespace Sporim.Application.Features.Auth.Commands.OAuthLogin;

public sealed record OAuthLoginCommand(
    string Provider,
    string ExternalAuthToken) : ICommand<OAuthLoginResult>;

public sealed record OAuthLoginResult(
    string AccessToken,
    bool IsNewUser,
    UserProfileReadModel User);
