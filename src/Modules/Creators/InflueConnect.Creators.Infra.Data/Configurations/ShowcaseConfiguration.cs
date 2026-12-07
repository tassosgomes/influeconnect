using InflueConnect.Creators.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class ShowcaseConfiguration : IEntityTypeConfiguration<Showcase>
{
    public const string AccountIndex = "ux_showcases_account_id";

    public void Configure(EntityTypeBuilder<Showcase> builder)
    {
        builder.ToTable("showcases");
        builder.HasKey(showcase => showcase.Id);
        builder.Property(showcase => showcase.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(showcase => showcase.AccountId).HasColumnName("account_id").IsRequired();
        builder.Property(showcase => showcase.Status).HasColumnName("status").IsRequired();
        builder.Property(showcase => showcase.PublicName).HasColumnName("public_name");
        builder.Property(showcase => showcase.Bio).HasColumnName("bio");
        builder.Property(showcase => showcase.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(showcase => showcase.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasIndex(showcase => showcase.AccountId).IsUnique().HasDatabaseName(AccountIndex);
        builder.Ignore(showcase => showcase.Missing);
        builder.Ignore(showcase => showcase.Events);
    }
}
