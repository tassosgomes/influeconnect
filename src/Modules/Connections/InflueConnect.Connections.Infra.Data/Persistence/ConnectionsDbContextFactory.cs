using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Connections.Infra.Data.Persistence;

public sealed class ConnectionsDbContextFactory : IDesignTimeDbContextFactory<ConnectionsDbContext>
{
    public ConnectionsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<ConnectionsDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", ConnectionsDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(ConnectionsDbContext).Assembly.FullName);
        });

        return new ConnectionsDbContext(optionsBuilder.Options);
    }
}
