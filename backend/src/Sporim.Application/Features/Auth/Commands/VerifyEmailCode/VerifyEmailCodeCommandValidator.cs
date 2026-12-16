using FluentValidation;
using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Application.Features.Auth.Commands.VerifyEmailCode;

public sealed class VerifyEmailCodeCommandValidator : AbstractValidator<VerifyEmailCodeCommand>
{
    public VerifyEmailCodeCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Введите адрес электронной почты.")
            .MaximumLength(EmailAddress.MaxLength)
            .WithMessage($"Адрес электронной почты не должен превышать {EmailAddress.MaxLength} символов.")
            .Must(raw => EmailAddress.Create(raw).IsSuccess)
            .WithMessage("Введите корректный адрес электронной почты.");

        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("Введите одноразовый код подтверждения.")
            .Must(raw => !string.IsNullOrWhiteSpace(raw) && raw.Trim().Length is >= 4 and <= 16)
            .WithMessage("Неверный или истёкший код подтверждения.");
    }
}
