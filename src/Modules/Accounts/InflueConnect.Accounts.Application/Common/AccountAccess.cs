using InflueConnect.Accounts.Contracts;
using InflueConnect.Accounts.Domain.Repositories;

namespace InflueConnect.Accounts.Application.Common;

public sealed class AccountAccess(IAccountRepository accounts, ITermsVersions terms) : IAccountsModuleContract
{
    public async Task<AccountAccessState?> GetAccessStateAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdWithTermsAsync(accountId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var current = await terms.GetCurrentAsync(cancellationToken);
        var latest = account.LatestTermsAcceptance();
        return new AccountAccessState(
            account.Role, account.Status, account.EmailConfirmed, latest?.Version == current.Version, account.SessionVersion);
    }
}
