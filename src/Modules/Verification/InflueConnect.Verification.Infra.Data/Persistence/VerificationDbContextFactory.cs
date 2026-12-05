using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InflueConnect.Verification.Infra.Data.Persistence;

public sealed class VerificationDbContextFactory : IDesignTimeDbContextFactory<VerificationDbContext>
{
    public VerificationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Database=influeconnect";

        var optionsBuilder = new DbContextOptionsBuilder<VerificationDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__ef_migrations_history", VerificationDbContext.SchemaName);
            npgsql.MigrationsAssembly(typeof(VerificationDbContext).Assembly.FullName);
        });

        return new VerificationDbContext(optionsBuilder.Options);
    }
}
