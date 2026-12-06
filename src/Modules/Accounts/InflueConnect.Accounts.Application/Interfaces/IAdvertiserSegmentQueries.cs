namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAdvertiserSegmentQueries
{
    Task<IReadOnlyList<AdvertiserSegmentOption>> ListActiveAsync(CancellationToken cancellationToken);
    Task<AdvertiserSegmentOption> FindAsync(string id, CancellationToken cancellationToken);
    Task<AdvertiserSegmentOption?> FindActiveAsync(string id, CancellationToken cancellationToken);
}
