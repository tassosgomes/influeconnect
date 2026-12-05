using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Reputation.Infra.Data.Persistence;

public sealed class ReputationDbContextFactory : IDesignTimeDbContextFactory<ReputationDbContext>
{
    public ReputationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<ReputationDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", ReputationDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(ReputationDbContext).Assembly.FullName);
        });

        return new ReputationDbContext(optionsBuilder.Options);
    }
}
