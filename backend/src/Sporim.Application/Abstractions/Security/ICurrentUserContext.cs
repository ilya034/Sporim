using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Application.Abstractions.Security;

public interface ICurrentUserContext
{
    UserId? UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
}
