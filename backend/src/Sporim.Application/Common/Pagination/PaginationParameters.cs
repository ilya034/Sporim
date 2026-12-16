namespace Sporim.Application.Common.Pagination;

public readonly record struct PaginationParameters
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public static PaginationParameters Default => new(DefaultPage, DefaultPageSize);

    public PaginationParameters()
        : this(DefaultPage, DefaultPageSize)
    {
    }

    public PaginationParameters(int page, int pageSize = DefaultPageSize)
    {
        Page = page < 1 ? DefaultPage : page;
        PageSize = pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);
    }

    public int Page { get; }
    public int PageSize { get; }
    public int Offset => (Page - 1) * PageSize;

    public PaginationParameters Normalize()
    {
        return Page < 1 || PageSize < 1 || PageSize > MaxPageSize
            ? new PaginationParameters(Page, PageSize)
            : this;
    }
}
