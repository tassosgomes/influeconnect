using InflueConnect.Creators.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class PhotoUploadConfiguration : IEntityTypeConfiguration<PhotoUpload>
{
    public void Configure(EntityTypeBuilder<PhotoUpload> builder)
    {
        builder.ToTable("photo_uploads");
        builder.HasKey(upload => upload.Id);
        builder.Property(upload => upload.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(upload => upload.ShowcaseId).HasColumnName("showcase_id");
        builder.Property(upload => upload.ContentType).HasColumnName("content_type").HasMaxLength(10);
        builder.Property(upload => upload.SizeInBytes).HasColumnName("size_in_bytes");
        builder.Property(upload => upload.ExpiresAt).HasColumnName("expires_at");
        builder.Property(upload => upload.UsedAt).HasColumnName("used_at");
        builder.HasIndex(upload => upload.ExpiresAt);
        builder.HasOne<Showcase>().WithMany().HasForeignKey(upload => upload.ShowcaseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
