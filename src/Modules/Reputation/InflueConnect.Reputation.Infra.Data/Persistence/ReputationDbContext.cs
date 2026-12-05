using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Reputation.Infra.Data.Persistence;

public sealed class ReputationDbContext(DbContextOptions<ReputationDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "reputation";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReputationDbContext).Assembly);
    }
}
