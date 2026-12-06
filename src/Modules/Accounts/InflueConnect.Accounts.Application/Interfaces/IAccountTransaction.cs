namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAccountTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
