namespace InflueConnect.SharedKernel.Application;

public sealed record PaginatedListInput(
    int Page = 1,
    int Size = 20,
    string? Sort = null,
    bool Descending = false);
