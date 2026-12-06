using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class AdvertiserSegmentConfiguration : IEntityTypeConfiguration<AdvertiserSegment>
{
    public void Configure(EntityTypeBuilder<AdvertiserSegment> builder)
    {
        builder.ToTable("advertiser_segments");
        builder.HasKey(segment => segment.Id);
        builder.Property(segment => segment.Id).HasColumnName("id").HasMaxLength(AdvertiserSegment.IdMaxLength);
        builder.Property(segment => segment.Name).HasColumnName("name").IsRequired();
        builder.Property(segment => segment.IsActive).HasColumnName("is_active");
    }
}
