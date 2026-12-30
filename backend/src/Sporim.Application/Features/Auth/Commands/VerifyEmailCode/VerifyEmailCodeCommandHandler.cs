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

namespace Sporim.Application.Features.Auth.Commands.VerifyEmailCode;

public sealed class VerifyEmailCodeCommandHandler(
    IValidator<VerifyEmailCodeCommand> validator,
    IEmailOtpService emailOtpService,
    IUserRepository userRepository,
    IWalletRepository walletRepository,
    IUserStatsRepository userStatsRepository,
    IUserProfileReadRepository userProfileReadRepository,
    IAuthTokenService authTokenService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<VerifyEmailCodeCommand, EmailCodeVerifiedResult>
{
    public async Task<Result<EmailCodeVerifiedResult>> HandleAsync(
        VerifyEmailCodeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<EmailCodeVerifiedResult>();
        }

        var emailResult = EmailAddress.Create(command.Email);
        if (emailResult.IsFailure)
        {
            return Result<EmailCodeVerifiedResult>.Failure(emailResult.Error!);
        }

        var email = emailResult.Value;
        var otpVerification = await emailOtpService.VerifyCodeAsync(email, command.Code.Trim(), cancellationToken);
        if (otpVerification.IsFailure)
        {
            return Result<EmailCodeVerifiedResult>.Failure(otpVerification.Error!);
        }

        var existingUser = await userRepository.GetByEmailAsync(email, cancellationToken);
        User user;

        if (existingUser is not null)
        {
            user = existingUser;
        }
        else
        {
            var createResult = await RegisterNewEmailUserAsync(email, cancellationToken);
            if (createResult.IsFailure)
            {
                return Result<EmailCodeVerifiedResult>.Failure(createResult.Error!);
            }

            user = createResult.Value;
        }

        var profile = await userProfileReadRepository.GetProfileByUserIdAsync(user.Id, cancellationToken);
        if (profile is null)
        {
            return Result<EmailCodeVerifiedResult>.Failure(DomainError.Internal(
                "Не удалось загрузить профиль пользователя после авторизации."));
        }

        var accessToken = authTokenService.IssueAccessToken(user);
        return Result<EmailCodeVerifiedResult>.Success(new EmailCodeVerifiedResult(accessToken, profile));
    }

    private async Task<Result<User>> RegisterNewEmailUserAsync(
        EmailAddress email,
        CancellationToken cancellationToken)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = dateTimeProvider.UtcNow;
            var userId = UserId.New();

            var username = await AuthUsernameHelper.GenerateNeutralAsync(userRepository, ct);
            var shortSuffix = username.Value.StartsWith("player_", StringComparison.Ordinal)
                ? username.Value["player_".Length..]
                : username.Value;

            var displayNameResult = DisplayName.Create($"Игрок {shortSuffix}");
            if (displayNameResult.IsFailure)
            {
                displayNameResult = DisplayName.Create(username.Value);
            }

            var userResult = User.RegisterWithEmail(
                id: userId,
                username: username,
                displayName: displayNameResult.Value,
                email: email,
                utcNow: now,
                role: UserRole.User,
                avatarUrl: $"https://api.dicebear.com/9.x/bottts/svg?seed={username.Value}");

            if (userResult.IsFailure)
            {
                return Result<User>.Failure(userResult.Error!);
            }

            var walletResult = Wallet.CreateWithWelcomeBonus(
                userId: userId,
                utcNow: now,
                description: "Стартовый бонус при регистрации по email");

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
}
