using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Accounts.Infra.Data.Persistence;

public sealed class AccountsUnitOfWork(AccountsDbContext dbContext)
    : ModuleUnitOfWork<AccountsDbContext>(dbContext), IAccountsUnitOfWork;
