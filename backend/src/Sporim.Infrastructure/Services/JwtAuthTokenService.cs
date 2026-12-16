using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sporim.Application.Abstractions.Security;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.Primitives;
using Sporim.Infrastructure.Options;

namespace Sporim.Infrastructure.Services;

internal sealed class JwtAuthTokenService : IAuthTokenService
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly SigningCredentials _signingCredentials;
    private readonly JsonWebTokenHandler _tokenHandler = new();

    public JwtAuthTokenService(JwtOptions options, IDateTimeProvider dateTimeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dateTimeProvider);

        options.Validate();

        _options = options;
        _dateTimeProvider = dateTimeProvider;

        var keyBytes = Encoding.UTF8.GetBytes(options.SigningKey);
        var securityKey = new SymmetricSecurityKey(keyBytes);
        _signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
    }

    public string IssueAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = _dateTimeProvider.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenLifetimeMinutes);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.Value.ToString(),
            [JwtRegisteredClaimNames.UniqueName] = user.Username.Value,
            [JwtRegisteredClaimNames.Name] = user.DisplayName.Value,
            ["role"] = user.Role.ToString().ToLowerInvariant(),
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N")
        };

        if (user.Email is not null)
        {
            claims[JwtRegisteredClaimNames.Email] = user.Email.Value;
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Claims = claims,
            NotBefore = now.UtcDateTime,
            IssuedAt = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = _signingCredentials
        };

        return _tokenHandler.CreateToken(descriptor);
    }
}
