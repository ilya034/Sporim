using FluentValidation;
using Sporim.Application.Features.Events;

namespace Sporim.Application.Features.Predictions.Queries.GetMyPredictions;

public sealed class GetMyPredictionsQueryValidator : AbstractValidator<GetMyPredictionsQuery>
{
    public GetMyPredictionsQueryValidator()
    {
        RuleFor(x => x.Status)
            .Must(raw => EventEnumParser.TryParseStatus(raw, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithName("status")
            .WithMessage("Некорректный статус события.");

        RuleFor(x => x.Category)
            .Must(raw => EventEnumParser.TryParseCategory(raw, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Category))
            .WithName("category")
            .WithMessage("Некорректная категория события.");
    }
}
