namespace Sporim.Infrastructure.Persistence.ReadRepositories;

internal readonly record struct OutcomeProjection(
    Guid Id,
    string Code,
    string Title,
    short SortOrder);
