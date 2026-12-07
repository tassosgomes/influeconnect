using InflueConnect.Creators.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class NicheConfiguration : IEntityTypeConfiguration<Niche>
{
    public void Configure(EntityTypeBuilder<Niche> builder)
    {
        builder.ToTable("niches");
        builder.HasKey(niche => niche.Id);
        builder.Property(niche => niche.Id).HasColumnName("id").HasMaxLength(64);
        builder.Property(niche => niche.Name).HasColumnName("name").IsRequired();
        builder.Property(niche => niche.DisplayOrder).HasColumnName("display_order");
        builder.Property(niche => niche.IsActive).HasColumnName("is_active");
    }
}
