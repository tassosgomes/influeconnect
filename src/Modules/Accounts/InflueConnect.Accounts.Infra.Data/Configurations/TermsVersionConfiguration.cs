using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class TermsVersionConfiguration : IEntityTypeConfiguration<TermsVersion>
{
    public void Configure(EntityTypeBuilder<TermsVersion> builder)
    {
        builder.ToTable("terms_versions");
        builder.HasKey(terms => terms.Version);
        builder.Property(terms => terms.Version).HasColumnName("version").HasMaxLength(32);
        builder.Property(terms => terms.PublishedAt).HasColumnName("published_at");
        builder.Property(terms => terms.Path).HasColumnName("path").IsRequired();
        builder.Property(terms => terms.IsCurrent).HasColumnName("is_current");
        builder.HasIndex(terms => terms.IsCurrent).IsUnique().HasFilter("is_current");
        builder.HasData(new TermsVersion(
            "2026-12-01",
            new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero),
            "/termos/2026-12-01",
            true));
    }
}
