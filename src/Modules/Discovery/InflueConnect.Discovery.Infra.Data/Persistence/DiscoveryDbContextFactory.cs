using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Discovery.Infra.Data.Persistence;

public sealed class DiscoveryDbContextFactory : IDesignTimeDbContextFactory<DiscoveryDbContext>
{
    public DiscoveryDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<DiscoveryDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", DiscoveryDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(DiscoveryDbContext).Assembly.FullName);
        });

        return new DiscoveryDbContext(optionsBuilder.Options);
    }
}
