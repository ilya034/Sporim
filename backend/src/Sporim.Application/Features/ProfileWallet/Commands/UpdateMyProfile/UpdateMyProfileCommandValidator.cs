using FluentValidation;
using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Application.Features.ProfileWallet.Commands.UpdateMyProfile;

public sealed class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        RuleFor(x => x)
            .Must(x => x.DisplayName is not null || x.Email is not null || x.ClearEmail || x.NotificationsEnabled.HasValue)
            .WithName("profile")
            .WithMessage("Укажите хотя бы одно поле для обновления профиля.");

        RuleFor(x => x.DisplayName)
            .Must(raw => DisplayName.Create(raw).IsSuccess)
            .When(x => x.DisplayName is not null)
            .WithName("displayName")
            .WithMessage($"Отображаемое имя должно содержать от 1 до {DisplayName.MaxLength} символов.");

        RuleFor(x => x.Email)
            .Must(raw => EmailAddress.Create(raw).IsSuccess)
            .When(x => !x.ClearEmail && x.Email is not null)
            .WithName("email")
            .WithMessage("Введите корректный адрес электронной почты.");
    }
}
