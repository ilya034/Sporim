using Sporim.Application.Common.Pagination;
using Sporim.Domain.Events.Enums;

namespace Sporim.Application.Features.Events.Queries;

public sealed record EventCatalogFilter(
    string? Search = null,
    EventCategory? Category = null,
    bool OnlyActive = false,
    EventStatus? Status = null,
    PaginationParameters Pagination = default);
