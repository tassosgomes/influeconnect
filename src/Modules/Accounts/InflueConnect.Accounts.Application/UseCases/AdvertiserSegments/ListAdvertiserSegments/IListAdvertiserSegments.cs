using InflueConnect.Accounts.Application.Interfaces;

namespace InflueConnect.Accounts.Application.UseCases.AdvertiserSegments.ListAdvertiserSegments;

public interface IListAdvertiserSegments
{
    Task<IReadOnlyList<AdvertiserSegmentOption>> ExecuteAsync(CancellationToken cancellationToken);
}
