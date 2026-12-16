using Sporim.Application.Abstractions.Messaging;

namespace Sporim.Application.Features.Auth.Commands.RequestEmailCode;

public sealed record RequestEmailCodeCommand(string Email) : ICommand<EmailCodeRequestedResult>;

public sealed record EmailCodeRequestedResult(int CooldownSeconds);
