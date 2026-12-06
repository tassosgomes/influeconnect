using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;

namespace InflueConnect.Accounts.Infra.Data.Persistence;

internal sealed class AccountTransaction(IDbContextTransaction transaction) : IAccountTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
