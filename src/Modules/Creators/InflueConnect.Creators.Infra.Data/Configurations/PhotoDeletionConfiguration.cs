using InflueConnect.Creators.Infra.Data.Photos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class PhotoDeletionConfiguration : IEntityTypeConfiguration<PhotoDeletion>
{
    public void Configure(EntityTypeBuilder<PhotoDeletion> builder)
    {
        builder.ToTable("photo_deletions");
        builder.HasKey(item => item.Key);
        builder.Property(item => item.Key).HasColumnName("object_key").ValueGeneratedNever();
    }
}
