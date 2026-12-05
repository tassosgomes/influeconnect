using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Verification.Infra.Data.Persistence;

public sealed class VerificationDbContext(DbContextOptions<VerificationDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "verification";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VerificationDbContext).Assembly);
    }
}
