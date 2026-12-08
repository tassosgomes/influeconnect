using InflueConnect.Creators.Domain.SeedWork;
using Microsoft.EntityFrameworkCore.Storage;

namespace InflueConnect.Creators.Infra.Data.Persistence;

internal sealed class ShowcaseTransaction(IDbContextTransaction transaction) : IShowcaseTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
