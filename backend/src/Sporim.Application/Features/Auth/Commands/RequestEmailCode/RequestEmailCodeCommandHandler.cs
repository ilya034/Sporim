using FluentValidation;
using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Common.Validation;
using Sporim.Domain.IdentityWallet.ValueObjects;
using Sporim.Domain.Primitives.Results;

namespace Sporim.Application.Features.Auth.Commands.RequestEmailCode;

public sealed class RequestEmailCodeCommandHandler(
    IValidator<RequestEmailCodeCommand> validator,
    IEmailOtpService emailOtpService)
    : ICommandHandler<RequestEmailCodeCommand, EmailCodeRequestedResult>
{
    public async Task<Result<EmailCodeRequestedResult>> HandleAsync(
        RequestEmailCodeCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToFailureResult<EmailCodeRequestedResult>();
        }

        var emailResult = EmailAddress.Create(command.Email);
        if (emailResult.IsFailure)
        {
            return Result<EmailCodeRequestedResult>.Failure(emailResult.Error!);
        }

        var dispatchResult = await emailOtpService.RequestCodeAsync(emailResult.Value, cancellationToken);
        if (dispatchResult.IsFailure)
        {
            return Result<EmailCodeRequestedResult>.Failure(dispatchResult.Error!);
        }

        return Result<EmailCodeRequestedResult>.Success(
            new EmailCodeRequestedResult(dispatchResult.Value.CooldownSeconds));
    }
}
