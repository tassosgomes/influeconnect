using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Escrow.Infra.Data.Persistence;

public sealed class EscrowDbContextFactory : IDesignTimeDbContextFactory<EscrowDbContext>
{
    public EscrowDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<EscrowDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", EscrowDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(EscrowDbContext).Assembly.FullName);
        });

        return new EscrowDbContext(optionsBuilder.Options);
    }
}
