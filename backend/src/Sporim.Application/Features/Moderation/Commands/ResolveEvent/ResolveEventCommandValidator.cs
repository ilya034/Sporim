using FluentValidation;

namespace Sporim.Application.Features.Moderation.Commands.ResolveEvent;

public sealed class ResolveEventCommandValidator : AbstractValidator<ResolveEventCommand>
{
    public ResolveEventCommandValidator()
    {
        RuleFor(x => x.WinningOutcomeId)
            .Must(id => !id.IsEmpty)
            .WithMessage("Укажите победивший исход события.");

        RuleFor(x => x.FactSummary)
            .NotEmpty()
            .WithMessage("Укажите описание официального факта резолюции.");
    }
}
