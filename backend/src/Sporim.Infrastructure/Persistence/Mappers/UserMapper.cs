using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Ids;
using Sporim.Infrastructure.Persistence.Entities;

namespace Sporim.Infrastructure.Persistence.Mappers;

internal static class UserMapper
{
    public static UserEntity ToEntity(User user)
    {
        return new UserEntity
        {
            Id = user.Id.Value,
            Username = user.Username.Value,
            DisplayName = user.DisplayName.Value,
            Email = user.Email?.Value,
            AuthProvider = user.ExternalAuth?.Provider,
            ExternalAuthId = user.ExternalAuth?.ExternalId,
            AvatarUrl = user.AvatarUrl,
            Role = user.Role,
            MarketAndResultNotificationsEnabled = user.Notifications.MarketAndResultNotificationsEnabled,
            CreatedAtUtc = user.CreatedAtUtc,
            UpdatedAtUtc = user.UpdatedAtUtc
        };
    }

    public static void ApplyToEntity(User user, UserEntity entity)
    {
        entity.Username = user.Username.Value;
        entity.DisplayName = user.DisplayName.Value;
        entity.Email = user.Email?.Value;
        entity.AuthProvider = user.ExternalAuth?.Provider;
        entity.ExternalAuthId = user.ExternalAuth?.ExternalId;
        entity.AvatarUrl = user.AvatarUrl;
        entity.MarketAndResultNotificationsEnabled = user.Notifications.MarketAndResultNotificationsEnabled;
        entity.UpdatedAtUtc = user.UpdatedAtUtc;
    }

    public static User ToDomain(UserEntity entity)
    {
        var username = RehydrationGuard.Unwrap(Username.Create(entity.Username), nameof(entity.Username));
        var displayName = RehydrationGuard.Unwrap(DisplayName.Create(entity.DisplayName), nameof(entity.DisplayName));
        var email = entity.Email is not null
            ? RehydrationGuard.Unwrap(EmailAddress.Create(entity.Email), nameof(entity.Email))
            : null;
        var externalAuth = entity.AuthProvider.HasValue && entity.ExternalAuthId is not null
            ? RehydrationGuard.Unwrap(
                ExternalAuthIdentity.Create(entity.AuthProvider.Value, entity.ExternalAuthId),
                nameof(entity.ExternalAuthId))
            : null;

        return User.Rehydrate(
            new UserId(entity.Id),
            username,
            displayName,
            email,
            externalAuth,
            entity.AvatarUrl,
            entity.Role,
            new NotificationSettings(entity.MarketAndResultNotificationsEnabled),
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);
    }
}
