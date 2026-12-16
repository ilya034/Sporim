using Sporim.Domain.IdentityWallet;

namespace Sporim.Application.Abstractions.Security;

public interface IAuthTokenService
{
    string IssueAccessToken(User user);
}
