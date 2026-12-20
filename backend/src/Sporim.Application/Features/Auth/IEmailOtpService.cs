using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Auth;

public sealed record EmailOtpDispatchResult(int CooldownSeconds);

public interface IEmailOtpService
{
    Task<Result<EmailOtpDispatchResult>> RequestCodeAsync(
        EmailAddress email,
        CancellationToken cancellationToken = default);

    Task<Result> VerifyCodeAsync(
        EmailAddress email,
        string code,
        CancellationToken cancellationToken = default);
}
