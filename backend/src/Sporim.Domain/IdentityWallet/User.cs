using Sporim.Domain.IdentityWallet.DomainEvents;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet;

public sealed class User : AggregateRoot<UserId>
{
    private User(
        UserId id,
        Username username,
        DisplayName displayName,
        EmailAddress? email,
        ExternalAuthIdentity? externalAuth,
        string? avatarUrl,
        UserRole role,
        NotificationSettings notifications,
        DateTimeOffset createdAtUtc,
        DateTimeOffset updatedAtUtc)
        : base(id)
    {
        Username = username;
        DisplayName = displayName;
        Email = email;
        ExternalAuth = externalAuth;
        AvatarUrl = avatarUrl;
        Role = role;
        Notifications = notifications;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public Username Username { get; private set; }
    public DisplayName DisplayName { get; private set; }
    public EmailAddress? Email { get; private set; }
    public ExternalAuthIdentity? ExternalAuth { get; private set; }
    public string? AvatarUrl { get; private set; }
    public UserRole Role { get; }
    public NotificationSettings Notifications { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static Result<User> RegisterWithEmail(
        UserId id,
        Username username,
        DisplayName displayName,
        EmailAddress email,
        DateTimeOffset utcNow,
        UserRole role = UserRole.User,
        string? avatarUrl = null)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(email);

        if (id.IsEmpty)
        {
            return Result<User>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        if (!Enum.IsDefined(role))
        {
            return Result<User>.Failure(DomainError.Validation("role", "Указана неизвестная роль пользователя."));
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var user = new User(
            id,
            username,
            displayName,
            email,
            null,
            NormalizeAvatarUrl(avatarUrl),
            role,
            NotificationSettings.Default,
            normalizedNow,
            normalizedNow);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(id, username, null, normalizedNow));
        return Result<User>.Success(user);
    }

    public static Result<User> RegisterWithExternalAuth(
        UserId id,
        Username username,
        DisplayName displayName,
        ExternalAuthIdentity externalAuth,
        DateTimeOffset utcNow,
        EmailAddress? email = null,
        UserRole role = UserRole.User,
        string? avatarUrl = null)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(externalAuth);

        if (id.IsEmpty)
        {
            return Result<User>.Failure(DomainError.Validation("userId",
                "Идентификатор пользователя не может быть пустым."));
        }

        if (!Enum.IsDefined(role))
        {
            return Result<User>.Failure(DomainError.Validation("role", "Указана неизвестная роль пользователя."));
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var user = new User(
            id,
            username,
            displayName,
            email,
            externalAuth,
            NormalizeAvatarUrl(avatarUrl),
            role,
            NotificationSettings.Default,
            normalizedNow,
            normalizedNow);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(id, username, externalAuth.Provider, normalizedNow));
        return Result<User>.Success(user);
    }

    public Result UpdateProfile(
        DisplayName displayName,
        EmailAddress? email,
        NotificationSettings notifications,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(notifications);

        if (email is null && ExternalAuth is null)
        {
            return Result.Failure(DomainError.Validation(
                "email",
                "Нельзя удалить email, пока не привязан внешний способ авторизации."));
        }

        var normalizedNow = utcNow.ToUniversalTime();
        DisplayName = displayName;
        Email = email;
        Notifications = notifications;
        UpdatedAtUtc = normalizedNow;

        RaiseDomainEvent(new UserProfileUpdatedDomainEvent(
            Id,
            DisplayName,
            Email,
            Notifications.MarketAndResultNotificationsEnabled,
            normalizedNow));

        return Result.Success();
    }

    public void LinkExternalAuth(ExternalAuthIdentity externalAuth, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(externalAuth);
        ExternalAuth = externalAuth;
        UpdatedAtUtc = utcNow.ToUniversalTime();
    }

    public void ChangeAvatar(string? avatarUrl, DateTimeOffset utcNow)
    {
        AvatarUrl = NormalizeAvatarUrl(avatarUrl);
        UpdatedAtUtc = utcNow.ToUniversalTime();
    }

    public bool HasModerationRights()
    {
        return Role is UserRole.Moderator or UserRole.Admin;
    }

    public bool IsAdmin()
    {
        return Role == UserRole.Admin;
    }

    private static string? NormalizeAvatarUrl(string? raw)
    {
        return string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
    }
}
