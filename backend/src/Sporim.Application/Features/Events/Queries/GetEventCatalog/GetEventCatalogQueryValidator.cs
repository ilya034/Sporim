using FluentValidation;
using Sporim.Application.Common.Pagination;

namespace Sporim.Application.Features.Events.Queries.GetEventCatalog;

public sealed class GetEventCatalogQueryValidator : AbstractValidator<GetEventCatalogQuery>
{
    public GetEventCatalogQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Номер страницы должен быть не меньше 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, PaginationParameters.MaxPageSize)
            .WithMessage($"Размер страницы должен быть от 1 до {PaginationParameters.MaxPageSize}.");

        RuleFor(x => x.Search)
            .MaximumLength(200)
            .When(x => x.Search is not null)
            .WithMessage("Поисковый запрос не должен превышать 200 символов.");
    }
}
