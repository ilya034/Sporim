using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Auth;

public interface IExternalAuthValidator
{
    Task<Result<ExternalAuthProfile>> ValidateAsync(
        AuthProvider provider,
        string externalAuthToken,
        CancellationToken cancellationToken = default);
}
