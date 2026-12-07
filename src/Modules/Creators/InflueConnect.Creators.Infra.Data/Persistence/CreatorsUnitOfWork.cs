using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Creators.Infra.Data.Configurations;
using InflueConnect.Infra.Persistence.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InflueConnect.Creators.Infra.Data.Persistence;

public sealed class CreatorsUnitOfWork(CreatorsDbContext dbContext)
    : ModuleUnitOfWork<CreatorsDbContext>(dbContext), ICreatorsUnitOfWork
{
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
