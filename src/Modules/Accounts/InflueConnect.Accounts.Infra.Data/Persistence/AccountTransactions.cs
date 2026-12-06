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
        return LockAsync(cancellationToken, AdvisoryLock(email));
    }

    public Task<IAccountTransaction> LockGoogleLoginAsync(string subject, string email, CancellationToken cancellationToken)
        => LockAsync(cancellationToken, AdvisoryLock("google:" + subject), AdvisoryLock(email));

    public Task LockAccountRowAsync(Guid accountId, CancellationToken cancellationToken)
        => dbContext.Database.ExecuteSqlInterpolatedAsync(AccountRowLock(accountId), cancellationToken);

    public Task<IAccountTransaction> LockAccountAsync(Guid accountId, CancellationToken cancellationToken)
        => LockAsync(cancellationToken, AccountRowLock(accountId));

    private static FormattableString AdvisoryLock(string value)
    {
        var key = BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        return $"SELECT pg_advisory_xact_lock({key})";
    }

    private static FormattableString AccountRowLock(Guid accountId)
        => $"SELECT id FROM accounts.accounts WHERE id = {accountId} FOR UPDATE";

    private async Task<IAccountTransaction> LockAsync(CancellationToken cancellationToken, params FormattableString[] locks)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var sql in locks)
            {
                await dbContext.Database.ExecuteSqlInterpolatedAsync(sql, cancellationToken);
            }
            return new AccountTransaction(transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
