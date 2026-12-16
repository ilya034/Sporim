using FluentValidation;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.Analytics;
using Sporim.Domain.IdentityWallet;
using Sporim.Domain.IdentityWallet.Enums;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Ids;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Auth.Commands.OAuthLogin;

public sealed class OAuthLoginCommandHandler(
    IValidator<OAuthLoginCommand> validator,
    IExternalAuthValidator externalAuthValidator,
    IUserRepository userRepository,
    IWalletRepository walletRepository,
    IUserStatsRepository userStatsRepository,
    IUserProfileReadRepository userProfileReadRepository,
    IAuthTokenService authTokenService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<OAuthLoginCommand, OAuthLoginResult>
{
    public async Task<Result<OAuthLoginResult>> HandleAsync(
        OAuthLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<OAuthLoginResult>();
        }

        if (!TryParseProvider(command.Provider, out var provider))
        {
            return Result<OAuthLoginResult>.Failure(DomainError.Validation(
                "provider",
                "Поддерживаются только провайдеры telegram и vk."));
        }

        var externalProfileResult = await externalAuthValidator.ValidateAsync(
            provider,
            command.ExternalAuthToken.Trim(),
            cancellationToken);

        if (externalProfileResult.IsFailure)
        {
            return Result<OAuthLoginResult>.Failure(externalProfileResult.Error!);
        }

        var externalProfile = externalProfileResult.Value;
        var identityResult = ExternalAuthIdentity.Create(externalProfile.Provider, externalProfile.ExternalId);
        if (identityResult.IsFailure)
        {
            return Result<OAuthLoginResult>.Failure(identityResult.Error!);
        }

        var externalIdentity = identityResult.Value;
        var existingUser = await userRepository.GetByExternalAuthAsync(externalIdentity, cancellationToken);

        User user;
        bool isNewUser;

        if (existingUser is not null)
        {
            user = existingUser;
            isNewUser = false;
        }
        else
        {
            var createResult = await RegisterNewExternalUserAsync(
                externalIdentity,
                externalProfile,
                cancellationToken);

            if (createResult.IsFailure)
            {
                return Result<OAuthLoginResult>.Failure(createResult.Error!);
            }

            user = createResult.Value;
            isNewUser = true;
        }

        var profile = await userProfileReadRepository.GetProfileByUserIdAsync(user.Id, cancellationToken);
        if (profile is null)
        {
            return Result<OAuthLoginResult>.Failure(DomainError.Internal(
                "Не удалось загрузить профиль пользователя после авторизации."));
        }

        var accessToken = authTokenService.IssueAccessToken(user);
        return Result<OAuthLoginResult>.Success(new OAuthLoginResult(accessToken, isNewUser, profile));
    }

    private async Task<Result<User>> RegisterNewExternalUserAsync(
        ExternalAuthIdentity externalIdentity,
        ExternalAuthProfile externalProfile,
        CancellationToken cancellationToken)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = dateTimeProvider.UtcNow;
            var userId = UserId.New();

            var baseUsername = !string.IsNullOrWhiteSpace(externalProfile.SuggestedUsername)
                ? externalProfile.SuggestedUsername
                : $"{externalIdentity.Provider.ToString().ToLowerInvariant()}_{externalIdentity.ExternalId}";

            var username = await AuthUsernameHelper.GenerateUniqueAsync(baseUsername, userRepository, ct);

            var displayNameRaw = !string.IsNullOrWhiteSpace(externalProfile.DisplayName)
                ? externalProfile.DisplayName
                : username.Value;

            var displayNameResult = DisplayName.Create(displayNameRaw);
            if (displayNameResult.IsFailure)
            {
                displayNameResult = DisplayName.Create(username.Value);
            }

            EmailAddress? email = null;
            if (!string.IsNullOrWhiteSpace(externalProfile.Email))
            {
                var emailResult = EmailAddress.Create(externalProfile.Email);
                if (emailResult.IsSuccess)
                {
                    var owner = await userRepository.GetByEmailAsync(emailResult.Value, ct);
                    if (owner is null)
                    {
                        email = emailResult.Value;
                    }
                }
            }

            var userResult = User.RegisterWithExternalAuth(
                id: userId,
                username: username,
                displayName: displayNameResult.Value,
                externalAuth: externalIdentity,
                utcNow: now,
                email: email,
                role: UserRole.User,
                avatarUrl: externalProfile.AvatarUrl);

            if (userResult.IsFailure)
            {
                return Result<User>.Failure(userResult.Error!);
            }

            var providerLabel = externalIdentity.Provider.ToString().ToUpperInvariant();
            var walletResult = Wallet.CreateWithWelcomeBonus(
                userId: userId,
                utcNow: now,
                description: $"Стартовый бонус при первом входе через {providerLabel}");

            if (walletResult.IsFailure)
            {
                return Result<User>.Failure(walletResult.Error!);
            }

            var statsResult = UserStats.CreateInitial(userId, now);
            if (statsResult.IsFailure)
            {
                return Result<User>.Failure(statsResult.Error!);
            }

            await userRepository.AddAsync(userResult.Value, ct);
            await walletRepository.AddAsync(walletResult.Value, ct);
            await userStatsRepository.AddAsync(statsResult.Value, ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Result<User>.Success(userResult.Value);
        }, cancellationToken);
    }

    private static bool TryParseProvider(string raw, out AuthProvider provider)
    {
        switch (raw.Trim().ToLowerInvariant())
        {
            case "telegram":
                provider = AuthProvider.Telegram;
                return true;
            case "vk":
                provider = AuthProvider.Vk;
                return true;
            default:
                provider = default;
                return false;
        }
    }
}
