using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Connections.Infra.Data.Persistence;

public sealed class ConnectionsDbContext(DbContextOptions<ConnectionsDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "connections";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ConnectionsDbContext).Assembly);
    }
}
