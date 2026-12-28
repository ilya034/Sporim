using FluentValidation;
using Sporim.Application.Features.Events;

namespace Sporim.Application.Features.ProfileWallet.Queries.GetLeaderboard;

public sealed class GetLeaderboardQueryValidator : AbstractValidator<GetLeaderboardQuery>
{
    public const int DefaultLimit = 50;
    public const int MaxLimit = 200;

    public GetLeaderboardQueryValidator()
    {
        RuleFor(x => x.Category)
            .Must(raw => EventEnumParser.TryParseCategory(raw, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Category))
            .WithName("category")
            .WithMessage("Некорректная категория события.");

        RuleFor(x => x.Limit)
            .InclusiveBetween(1, MaxLimit)
            .When(x => x.Limit.HasValue)
            .WithName("limit")
            .WithMessage($"Лимит записей должен быть в диапазоне от 1 до {MaxLimit}.");
    }
}
