namespace InflueConnect.Api.ApiModels.Responses;

public sealed record PaginationMetadata(
    int Page,
    int Size,
    int TotalItems,
    int TotalPages);
