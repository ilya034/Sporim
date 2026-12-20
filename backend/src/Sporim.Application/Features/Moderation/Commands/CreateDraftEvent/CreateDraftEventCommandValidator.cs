using FluentValidation;
using Sporim.Domain.Events;

namespace Sporim.Application.Features.Moderation.Commands.CreateDraftEvent;

public sealed class CreateDraftEventCommandValidator : AbstractValidator<CreateDraftEventCommand>
{
    public CreateDraftEventCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Заголовок события обязателен.");

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Описание события обязательно.");

        RuleFor(x => x.ResolutionRules)
            .NotEmpty()
            .WithMessage("Правила резолюции события обязательны.");

        RuleFor(x => x.Outcomes)
            .NotNull()
            .Must(o => o is { Count: >= PredictionEvent.MinimumOutcomesCount })
            .WithMessage($"Событие должно содержать минимум {PredictionEvent.MinimumOutcomesCount} варианта исхода.");
    }
}
