namespace InflueConnect.Accounts.Application.Interfaces;

public interface IAccountTransactions
{
    Task<IAccountTransaction> LockEmailAsync(string email, CancellationToken cancellationToken);
    Task<IAccountTransaction> LockGoogleLoginAsync(string subject, string email, CancellationToken cancellationToken);
    Task LockAccountRowAsync(Guid accountId, CancellationToken cancellationToken);
    Task<IAccountTransaction> LockAccountAsync(Guid accountId, CancellationToken cancellationToken);
}
