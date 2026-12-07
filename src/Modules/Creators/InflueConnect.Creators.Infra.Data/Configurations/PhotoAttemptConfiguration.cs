using InflueConnect.Creators.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class PhotoAttemptConfiguration : IEntityTypeConfiguration<PhotoAttempt>
{
    public void Configure(EntityTypeBuilder<PhotoAttempt> builder)
    {
        builder.ToTable("photo_attempts");
        builder.HasKey(attempt => attempt.Id);
        builder.Property(attempt => attempt.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(attempt => attempt.UploadId).HasColumnName("upload_id");
        builder.HasOne<PhotoUpload>().WithMany().HasForeignKey(attempt => attempt.UploadId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
