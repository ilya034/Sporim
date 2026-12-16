using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Features.ProfileWallet.Queries;

namespace Sporim.Application.Features.Auth.Commands.VerifyEmailCode;

public sealed record VerifyEmailCodeCommand(
    string Email,
    string Code) : ICommand<EmailCodeVerifiedResult>;

public sealed record EmailCodeVerifiedResult(
    string AccessToken,
    UserProfileReadModel User);
