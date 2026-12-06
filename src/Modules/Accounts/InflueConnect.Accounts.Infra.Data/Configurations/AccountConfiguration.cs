using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(account => account.Role).HasColumnName("role").HasMaxLength(16).IsRequired();
        builder.Property(account => account.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
        builder.Property(account => account.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Property(account => account.CreatedAt).HasColumnName("created_at");
        builder.Property(account => account.EmailConfirmed).HasColumnName("email_confirmed");
        builder.Property(account => account.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        builder.Property(account => account.SessionVersion).HasColumnName("session_version");
        builder.HasMany(account => account.AdminActions).WithOne().HasForeignKey("account_id").IsRequired();
        builder.HasMany(account => account.TermsAcceptances).WithOne().HasForeignKey("account_id").IsRequired();
        builder.OwnsOne(account => account.AdvertiserProfile, profile =>
        {
            profile.Property(value => value.SegmentId).HasColumnName("advertiser_segment_id")
                .HasMaxLength(AdvertiserSegment.IdMaxLength).IsRequired();
            profile.Property(value => value.Scope).HasColumnName("target_region_scope").HasMaxLength(12).IsRequired();
            profile.Property(value => value.StateCode).HasColumnName("target_region_state_code")
                .HasMaxLength(TargetRegion.StateCodeLength);
            profile.Property(value => value.MunicipalityCode).HasColumnName("target_region_municipality_code")
                .HasMaxLength(TargetRegion.MunicipalityCodeLength);
            profile.HasOne<AdvertiserSegment>().WithMany().HasForeignKey(value => value.SegmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Ignore(account => account.Events);
    }
}
