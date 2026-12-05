using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Engagements.Infra.Data.Persistence;

public sealed class EngagementsDbContextFactory : IDesignTimeDbContextFactory<EngagementsDbContext>
{
    public EngagementsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<EngagementsDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", EngagementsDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(EngagementsDbContext).Assembly.FullName);
        });

        return new EngagementsDbContext(optionsBuilder.Options);
    }
}
