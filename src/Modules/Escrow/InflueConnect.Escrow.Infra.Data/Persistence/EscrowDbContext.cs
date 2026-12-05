using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Escrow.Infra.Data.Persistence;

public sealed class EscrowDbContext(DbContextOptions<EscrowDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "escrow";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EscrowDbContext).Assembly);
    }
}
