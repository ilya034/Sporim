using FluentValidation;
using Sporim.Domain.IdentityWallet.ValueObjects;

namespace Sporim.Application.Features.Auth.Commands.RequestEmailCode;

public sealed class RequestEmailCodeCommandValidator : AbstractValidator<RequestEmailCodeCommand>
{
    public RequestEmailCodeCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Введите адрес электронной почты.")
            .MaximumLength(EmailAddress.MaxLength)
            .WithMessage($"Адрес электронной почты не должен превышать {EmailAddress.MaxLength} символов.")
            .Must(raw => EmailAddress.Create(raw).IsSuccess)
            .WithMessage("Введите корректный адрес электронной почты.");
    }
}
