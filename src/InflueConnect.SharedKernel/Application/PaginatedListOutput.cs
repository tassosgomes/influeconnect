namespace InflueConnect.SharedKernel.Application;

public sealed record PaginatedListOutput<TItem>(
    int Page,
    int Size,
    int TotalItems,
    IReadOnlyList<TItem> Items);
