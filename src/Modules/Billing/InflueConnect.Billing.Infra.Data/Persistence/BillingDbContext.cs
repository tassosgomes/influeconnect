using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Billing.Infra.Data.Persistence;

public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "billing";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillingDbContext).Assembly);
    }
}
