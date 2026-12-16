using Sporim.Domain.IdentityWallet.DomainEvents;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Domain.IdentityWallet;

public sealed class User : AggregateRoot<UserId>
{
    public const int MaxAvatarUrlLength = 2048;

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

        var avatarValidation = ValidateAvatarUrl(avatarUrl);
        if (avatarValidation.IsFailure)
        {
            return Result<User>.Failure(avatarValidation.Error!);
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var user = new User(
            id,
            username,
            displayName,
            email,
            null,
            avatarValidation.Value,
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

        var avatarValidation = ValidateAvatarUrl(avatarUrl);
        if (avatarValidation.IsFailure)
        {
            return Result<User>.Failure(avatarValidation.Error!);
        }

        var normalizedNow = utcNow.ToUniversalTime();
        var user = new User(
            id,
            username,
            displayName,
            email,
            externalAuth,
            avatarValidation.Value,
            role,
            NotificationSettings.Default,
            normalizedNow,
            normalizedNow);

        user.RaiseDomainEvent(new UserRegisteredDomainEvent(id, username, externalAuth.Provider, normalizedNow));
        return Result<User>.Success(user);
    }

    public static User Rehydrate(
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
    {
        if (id.IsEmpty)
        {
            throw new ArgumentException("Идентификатор пользователя не может быть пустым.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(notifications);

        if (email is null && externalAuth is null)
        {
            throw new ArgumentException("У пользователя должен быть указан email или внешний способ авторизации.");
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Указана неизвестная роль пользователя.");
        }

        return new User(
            id,
            username,
            displayName,
            email,
            externalAuth,
            avatarUrl,
            role,
            notifications,
            createdAtUtc,
            updatedAtUtc);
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
            normalizedNow,
            AvatarUrl));

        return Result.Success();
    }

    public Result LinkExternalAuth(ExternalAuthIdentity externalAuth, DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(externalAuth);

        if (ExternalAuth is not null)
        {
            return ExternalAuth == externalAuth
                ? Result.Success()
                : Result.Failure(DomainError.Validation(
                    "externalAuth",
                    "К профилю уже привязан другой внешний способ авторизации."));
        }

        ExternalAuth = externalAuth;
        UpdatedAtUtc = utcNow.ToUniversalTime();
        return Result.Success();
    }

    public Result ChangeAvatar(string? avatarUrl, DateTimeOffset utcNow)
    {
        var avatarValidation = ValidateAvatarUrl(avatarUrl);
        if (avatarValidation.IsFailure)
        {
            return Result.Failure(avatarValidation.Error!);
        }

        var normalizedAvatar = avatarValidation.Value;
        if (string.Equals(AvatarUrl, normalizedAvatar, StringComparison.Ordinal))
        {
            return Result.Success();
        }

        var normalizedNow = utcNow.ToUniversalTime();
        AvatarUrl = normalizedAvatar;
        UpdatedAtUtc = normalizedNow;

        RaiseDomainEvent(new UserProfileUpdatedDomainEvent(
            Id,
            DisplayName,
            Email,
            Notifications.MarketAndResultNotificationsEnabled,
            normalizedNow,
            AvatarUrl));

        return Result.Success();
    }

    public bool HasModerationRights()
    {
        return Role is UserRole.Moderator or UserRole.Admin;
    }

    public bool IsAdmin()
    {
        return Role == UserRole.Admin;
    }

    private static Result<string?> ValidateAvatarUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<string?>.Success(null);
        }

        var trimmed = raw.Trim();
        if (trimmed.Length > MaxAvatarUrlLength)
        {
            return Result<string?>.Failure(DomainError.Validation(
                "avatarUrl",
                $"Ссылка на аватар не должна превышать {MaxAvatarUrlLength} символов."));
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return Result<string?>.Failure(DomainError.Validation(
                "avatarUrl",
                "Ссылка на аватар должна быть абсолютным HTTP/HTTPS URL."));
        }

        return Result<string?>.Success(uri.AbsoluteUri);
    }
}
