namespace InflueConnect.Creators.Domain.SeedWork;

public interface IShowcaseTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
