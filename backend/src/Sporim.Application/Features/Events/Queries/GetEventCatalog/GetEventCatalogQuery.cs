using Sporim.Application.Abstractions.Messaging;
using Sporim.Application.Common.Pagination;

namespace Sporim.Application.Features.Events.Queries.GetEventCatalog;

public sealed record GetEventCatalogQuery(
    string? Search = null,
    string? Category = null,
    bool OnlyActive = false,
    string? Status = null,
    int Page = PaginationParameters.DefaultPage,
    int PageSize = PaginationParameters.DefaultPageSize) : IQuery<PagedResult<EventCardReadModel>>;
