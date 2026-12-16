using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.Primitives.Ids;

namespace Sporim.Api.Auth;

public sealed class HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor) : ICurrentUserContext
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated =>
        Principal?.Identity?.IsAuthenticated == true && UserId.HasValue;

    public UserId? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(raw, out var parsed) && parsed != Guid.Empty
                ? new UserId(parsed)
                : null;
        }
    }

    public UserRole? Role
    {
        get
        {
            var raw = Principal?.FindFirstValue("role")
                ?? Principal?.FindFirstValue(ClaimTypes.Role);

            return raw?.Trim().ToLowerInvariant() switch
            {
                "user" => UserRole.User,
                "moderator" => UserRole.Moderator,
                "admin" => UserRole.Admin,
                _ => null
            };
        }
    }
}
