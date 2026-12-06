using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class AdminActionConfiguration : IEntityTypeConfiguration<AdminAction>
{
    public void Configure(EntityTypeBuilder<AdminAction> builder)
    {
        builder.ToTable("admin_actions");
        builder.HasKey(action => action.Id);
        builder.Property(action => action.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(action => action.Action).HasColumnName("action").HasMaxLength(16).IsRequired();
        builder.Property(action => action.Reason).HasColumnName("reason").HasMaxLength(AdminAction.ReasonMaximumLength)
            .IsRequired();
        builder.Property(action => action.PerformedBy).HasColumnName("performed_by");
        builder.Property(action => action.PerformedAt).HasColumnName("performed_at");
        // Preserve action order when two transitions have identical timestamps.
        builder.Property<long>("sequence").UseIdentityAlwaysColumn();
        builder.HasIndex("account_id", nameof(AdminAction.PerformedAt), "sequence");
    }
}
