using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Discovery.Infra.Data.Persistence;

public sealed class DiscoveryDbContext(DbContextOptions<DiscoveryDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "discovery";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DiscoveryDbContext).Assembly);
    }
}
