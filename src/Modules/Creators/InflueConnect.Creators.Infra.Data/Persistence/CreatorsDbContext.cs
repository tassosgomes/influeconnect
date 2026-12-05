using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Creators.Infra.Data.Persistence;

public sealed class CreatorsDbContext(DbContextOptions<CreatorsDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "creators";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CreatorsDbContext).Assembly);
    }
}
