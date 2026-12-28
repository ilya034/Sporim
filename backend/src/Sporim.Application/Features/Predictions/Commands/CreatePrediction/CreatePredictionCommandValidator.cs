using FluentValidation;
using Sporim.Domain.Predictions.ValueObjects;

namespace Sporim.Application.Features.Predictions.Commands.CreatePrediction;

public sealed class CreatePredictionCommandValidator : AbstractValidator<CreatePredictionCommand>
{
    public CreatePredictionCommandValidator()
    {
        RuleFor(x => x.IdempotencyKeyRaw)
            .Must(raw => !string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out var parsed) && parsed != Guid.Empty)
            .WithName("idempotencyKey")
            .WithMessage("Заголовок Idempotency-Key должен содержать непустой UUID.");

        RuleFor(x => x.OutcomeId)
            .Must(id => !id.IsEmpty)
            .WithName("outcomeId")
            .WithMessage("Идентификатор исхода обязателен.");

        RuleFor(x => x.Stake)
            .GreaterThanOrEqualTo(0)
            .WithName("stake")
            .WithMessage("Ставка не может быть отрицательной.");

        RuleFor(x => x.Thesis)
            .Must(thesis => string.IsNullOrWhiteSpace(thesis) || thesis.Trim().Length <= ThesisText.MaxLength)
            .WithName("thesis")
            .WithMessage($"Аргумент прогноза не должен превышать {ThesisText.MaxLength} символов.");

        RuleFor(x => x.EstimatedProbability)
            .InclusiveBetween(EstimatedProbability.MinValue, EstimatedProbability.MaxValue)
            .When(x => x.EstimatedProbability.HasValue)
            .WithName("estimatedProbability")
            .WithMessage($"Оценка вероятности должна быть в диапазоне от {EstimatedProbability.MinValue} до {EstimatedProbability.MaxValue}.");

        RuleFor(x => x.ExpectedCoefficient)
            .GreaterThan(0m)
            .When(x => x.ExpectedCoefficient.HasValue)
            .WithName("expectedCoefficient")
            .WithMessage("Ожидаемый коэффициент должен быть положительным.");
    }
}
