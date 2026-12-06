namespace InflueConnect.Accounts.Contracts;

public interface IAccountsModuleContract
{
    Task<AccountAccessState?> GetAccessStateAsync(Guid accountId, CancellationToken cancellationToken);
}
