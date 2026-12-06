using InflueConnect.Accounts.Domain.Entities;

namespace InflueConnect.Accounts.Domain.Repositories;

public interface IAccountRepository
{
    Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<Guid?> FindIdByEmailAsync(string email, CancellationToken cancellationToken);
    Task<Account?> FindTrackedAsync(Guid id, CancellationToken cancellationToken);
    Task<Account?> FindByIdWithTermsAsync(Guid id, CancellationToken cancellationToken);
    Task<Account?> FindTrackedWithTermsAsync(Guid id, CancellationToken cancellationToken);
    Task<Account> GetAsync(Guid id, CancellationToken cancellationToken);
    void Add(Account account);
}
