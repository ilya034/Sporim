using FluentValidation;
using Sporim.Application.Abstractions.Data;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Abstractions.Security;
using Sporim.Application.Common.Validation;
using Sporim.Application.Features.ProfileWallet.Queries;
using Sporim.Domain.IdentityWallet.Repositories;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.ProfileWallet.Commands.UpdateMyProfile;

public sealed class UpdateMyProfileCommandHandler(
    IValidator<UpdateMyProfileCommand> validator,
    ICurrentUserContext currentUserContext,
    IUserRepository userRepository,
    IUserProfileReadRepository userProfileReadRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<UpdateMyProfileCommand, UserProfileReadModel>
{
    public async Task<Result<UserProfileReadModel>> HandleAsync(
        UpdateMyProfileCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!currentUserContext.IsAuthenticated || !currentUserContext.UserId.HasValue)
        {
            return Result<UserProfileReadModel>.Failure(DomainError.Unauthorized());
        }

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<UserProfileReadModel>();
        }

        var userId = currentUserContext.UserId.Value;
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<UserProfileReadModel>.Failure(DomainError.Unauthorized("Профиль пользователя не найден."));
        }

        var targetDisplayName = user.DisplayName;
        if (command.DisplayName is not null)
        {
            var displayNameResult = DisplayName.Create(command.DisplayName);
            if (displayNameResult.IsFailure)
            {
                return Result<UserProfileReadModel>.Failure(displayNameResult.Error!);
            }

            targetDisplayName = displayNameResult.Value;
        }

        var targetEmail = user.Email;
        if (command.ClearEmail)
        {
            targetEmail = null;
        }
        else if (command.Email is not null)
        {
            var emailResult = EmailAddress.Create(command.Email);
            if (emailResult.IsFailure)
            {
                return Result<UserProfileReadModel>.Failure(emailResult.Error!);
            }

            targetEmail = emailResult.Value;
            if (user.Email != targetEmail)
            {
                var existingOwner = await userRepository.GetByEmailAsync(targetEmail, cancellationToken);
                if (existingOwner is not null && existingOwner.Id != user.Id)
                {
                    return Result<UserProfileReadModel>.Failure(DomainError.Validation(
                        "email",
                        "Этот адрес электронной почты уже используется другим пользователем."));
                }
            }
        }

        var targetNotifications = command.NotificationsEnabled.HasValue
            ? new NotificationSettings(command.NotificationsEnabled.Value)
            : user.Notifications;

        var updateResult = user.UpdateProfile(
            targetDisplayName,
            targetEmail,
            targetNotifications,
            dateTimeProvider.UtcNow);

        if (updateResult.IsFailure)
        {
            return Result<UserProfileReadModel>.Failure(updateResult.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedProfile = await userProfileReadRepository.GetProfileByUserIdAsync(userId, cancellationToken);
        return updatedProfile is null
            ? Result<UserProfileReadModel>.Failure(DomainError.Internal("Не удалось загрузить обновлённый профиль."))
            : Result<UserProfileReadModel>.Success(updatedProfile);
    }
}
