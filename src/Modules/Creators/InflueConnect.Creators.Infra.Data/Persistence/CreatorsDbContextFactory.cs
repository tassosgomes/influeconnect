using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Creators.Infra.Data.Persistence;

public sealed class CreatorsDbContextFactory : IDesignTimeDbContextFactory<CreatorsDbContext>
{
    public CreatorsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<CreatorsDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", CreatorsDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(CreatorsDbContext).Assembly.FullName);
        });

        return new CreatorsDbContext(optionsBuilder.Options);
    }
}
