using Sporim.Domain.Primitives;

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
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Username Username { get; private set; }
    public DisplayName DisplayName { get; private set; }
    public EmailAddress? Email { get; private set; }
    public ExternalAuthIdentity? ExternalAuth { get; private set; }
    public string? AvatarUrl { get; private set; }
    public UserRole Role { get; private set; }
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
        if (id.IsEmpty)
        {
            return Result<User>.Failure(DomainError.Validation("userId", "Идентификатор пользователя не может быть пустым."));
        }

        var user = new User(
            id,
            username,
            displayName,
            email,
            externalAuth: null,
            NormalizeAvatarUrl(avatarUrl),
            role,
            NotificationSettings.Default,
            utcNow,
            utcNow);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(id, username, AuthProvider: null, utcNow));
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
        if (id.IsEmpty)
        {
            return Result<User>.Failure(DomainError.Validation("userId", "Идентификатор пользователя не может быть пустым."));
        }

        var user = new User(
            id,
            username,
            displayName,
            email,
            externalAuth,
            NormalizeAvatarUrl(avatarUrl),
            role,
            NotificationSettings.Default,
            utcNow,
            utcNow);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(id, username, externalAuth.Provider, utcNow));
        return Result<User>.Success(user);
    }

    public Result UpdateProfile(
        DisplayName displayName,
        EmailAddress? email,
        NotificationSettings notifications,
        DateTimeOffset utcNow)
    {
        if (email is null && ExternalAuth is null)
        {
            return Result.Failure(DomainError.Validation(
                "email",
                "Нельзя удалить email, пока не привязан внешний способ авторизации."));
        }

        DisplayName = displayName;
        Email = email;
        Notifications = notifications;
        UpdatedAtUtc = utcNow;

        RaiseDomainEvent(new UserProfileUpdatedDomainEvent(
            Id,
            DisplayName,
            Email,
            Notifications.MarketAndResultNotificationsEnabled,
            utcNow));

        return Result.Success();
    }

    public void LinkExternalAuth(ExternalAuthIdentity externalAuth, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(externalAuth);
        ExternalAuth = externalAuth;
        UpdatedAtUtc = utcNow;
    }

    public void ChangeAvatar(string? avatarUrl, DateTimeOffset utcNow)
    {
        AvatarUrl = NormalizeAvatarUrl(avatarUrl);
        UpdatedAtUtc = utcNow;
    }

    public bool HasModerationRights() => Role is UserRole.Moderator or UserRole.Admin;

    public bool IsAdmin() => Role == UserRole.Admin;

    private static string? NormalizeAvatarUrl(string? raw) =>
        string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
}
