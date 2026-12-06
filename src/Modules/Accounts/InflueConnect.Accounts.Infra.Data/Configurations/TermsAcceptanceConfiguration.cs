using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class TermsAcceptanceConfiguration : IEntityTypeConfiguration<TermsAcceptance>
{
    public void Configure(EntityTypeBuilder<TermsAcceptance> builder)
    {
        builder.ToTable("terms_acceptances");
        builder.HasKey(acceptance => acceptance.Id);
        builder.Property(acceptance => acceptance.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(acceptance => acceptance.Version).HasColumnName("version").HasMaxLength(32).IsRequired();
        builder.Property(acceptance => acceptance.AcceptedAt).HasColumnName("accepted_at");
        builder.Property(acceptance => acceptance.IsOperational).HasColumnName("is_operational");
        builder.HasOne<TermsVersion>().WithMany().HasForeignKey(acceptance => acceptance.Version).OnDelete(DeleteBehavior.Restrict);
    }
}
