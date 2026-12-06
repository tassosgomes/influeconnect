using System.Collections.Concurrent;
using InflueConnect.Accounts.Contracts;

namespace InflueConnect.EndToEndTests.Accounts;

internal sealed class AccountAccessProbe : IAccountsModuleContract
{
    private readonly ConcurrentQueue<Guid> _lookups = new();

    public IReadOnlyCollection<Guid> Lookups => _lookups;

    public Task<AccountAccessState?> GetAccessStateAsync(Guid accountId, CancellationToken cancellationToken)
    {
        _lookups.Enqueue(accountId);
        return Task.FromResult<AccountAccessState?>(null);
    }
}
