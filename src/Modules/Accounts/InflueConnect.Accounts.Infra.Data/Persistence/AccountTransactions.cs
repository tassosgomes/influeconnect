using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Persistence;

public sealed class AccountTransactions(AccountsDbContext dbContext) : IAccountTransactions
{
    public Task<IAccountTransaction> LockEmailAsync(string email, CancellationToken cancellationToken)
    {
        // Serialize registrations before looking up the address without sending it as a lock parameter.
        var lockKey = BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(email)));
        return LockAsync($"SELECT pg_advisory_xact_lock({lockKey})", cancellationToken);
    }

    public Task<IAccountTransaction> LockAccountAsync(Guid accountId, CancellationToken cancellationToken)
        => LockAsync($"SELECT id FROM accounts.accounts WHERE id = {accountId} FOR UPDATE", cancellationToken);

    private async Task<IAccountTransaction> LockAsync(FormattableString sql, CancellationToken cancellationToken)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(sql, cancellationToken);
            return new AccountTransaction(transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
