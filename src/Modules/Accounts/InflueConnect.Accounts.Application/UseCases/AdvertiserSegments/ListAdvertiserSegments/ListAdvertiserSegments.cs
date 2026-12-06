using InflueConnect.Accounts.Application.Interfaces;

namespace InflueConnect.Accounts.Application.UseCases.AdvertiserSegments.ListAdvertiserSegments;

public sealed class ListAdvertiserSegments(IAdvertiserSegmentQueries segments) : IListAdvertiserSegments
{
    public Task<IReadOnlyList<AdvertiserSegmentOption>> ExecuteAsync(CancellationToken cancellationToken)
        => segments.ListActiveAsync(cancellationToken);
}
