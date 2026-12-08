using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Infra.Data.Configurations;
using InflueConnect.Infra.Persistence.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InflueConnect.Creators.Infra.Data.Persistence;

public sealed class CreatorsUnitOfWork : ModuleUnitOfWork<CreatorsDbContext>, ICreatorsUnitOfWork
{
    private readonly CreatorsDbContext _dbContext;

    public CreatorsUnitOfWork(CreatorsDbContext dbContext) : base(dbContext) => _dbContext = dbContext;

    public async Task<IShowcaseTransaction> LockShowcaseAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM creators.showcases WHERE account_id = {accountId} FOR UPDATE", cancellationToken);
            return new ShowcaseTransaction(transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public async Task<bool> TryCommitShowcaseCreationAsync(CancellationToken cancellationToken)
    {
        try
        {
            await CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: ShowcaseConfiguration.AccountIndex
        })
        {
            foreach (var entry in exception.Entries)
            {
                entry.State = EntityState.Detached;
            }

            return false;
        }
    }
}
