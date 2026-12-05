using InflueConnect.SharedKernel.Application;

namespace InflueConnect.Api.ApiModels.Responses;

public sealed record PaginatedResponse<TItem>(
    IReadOnlyList<TItem> Data,
    PaginationMetadata Pagination)
{
    public static PaginatedResponse<TItem> FromOutput(PaginatedListOutput<TItem> output)
    {
        ArgumentNullException.ThrowIfNull(output);

        var totalPages = output.Size > 0
            ? (int)Math.Ceiling(output.TotalItems / (double)output.Size)
            : 0;

        return new PaginatedResponse<TItem>(
            output.Items,
            new PaginationMetadata(output.Page, output.Size, output.TotalItems, totalPages));
    }
}
