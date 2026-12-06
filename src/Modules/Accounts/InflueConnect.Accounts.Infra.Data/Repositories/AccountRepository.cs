using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Repositories;

public sealed class AccountRepository(AccountsDbContext dbContext) : IAccountRepository
{
    public Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        => dbContext.Set<Account>().SingleOrDefaultAsync(account => account.Email == email, cancellationToken);

    public Task<Guid?> FindIdByEmailAsync(string email, CancellationToken cancellationToken)
        => dbContext.Set<Account>().Where(account => account.Email == email)
            .Select(account => (Guid?)account.Id).SingleOrDefaultAsync(cancellationToken);

    public Task<Account?> FindTrackedAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Set<Account>().SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<Account?> FindByIdWithTermsAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Set<Account>().AsNoTracking().Include(account => account.TermsAcceptances)
            .SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<Account?> FindTrackedWithTermsAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Set<Account>().Include(account => account.TermsAcceptances)
            .SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<Account> GetAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Set<Account>().SingleAsync(account => account.Id == id, cancellationToken);

    public void Add(Account account) => dbContext.Set<Account>().Add(account);
}
