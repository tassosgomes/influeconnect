using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Engagements.Infra.Data.Persistence;

public sealed class EngagementsDbContext(DbContextOptions<EngagementsDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "engagements";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EngagementsDbContext).Assembly);
    }
}
