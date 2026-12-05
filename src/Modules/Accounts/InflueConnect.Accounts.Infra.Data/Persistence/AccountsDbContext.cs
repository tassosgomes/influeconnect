using InflueConnect.Infra.Persistence.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Persistence;

public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
    : ModuleDbContext(options)
{
    public const string SchemaName = "accounts";

    public override string Schema => SchemaName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountsDbContext).Assembly);
    }
}
