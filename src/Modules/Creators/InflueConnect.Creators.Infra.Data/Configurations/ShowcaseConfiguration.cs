using System.Text.Json;
using InflueConnect.Creators.Domain.Entities;
using InflueConnect.Creators.Domain.ValueObjects;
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
        builder.Property(showcase => showcase.MediaKit).HasColumnName("media_kit").HasColumnType("jsonb")
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default),
                value => JsonSerializer.Deserialize<ShowcaseMediaKit>(value, JsonSerializerOptions.Default));
        builder.Property(showcase => showcase.AccountId).HasColumnName("account_id").IsRequired();
        builder.Property(showcase => showcase.Status).HasColumnName("status").IsRequired();
        builder.Property(showcase => showcase.PublicName).HasColumnName("public_name");
        builder.Property(showcase => showcase.Bio).HasColumnName("bio");
        builder.Property(showcase => showcase.PhotoKey).HasColumnName("photo_key");
        builder.Property(showcase => showcase.PhotoUpdatedAt).HasColumnName("photo_updated_at");
        builder.HasIndex(showcase => showcase.PhotoKey);
        builder.Property(showcase => showcase.MunicipalityCode).HasColumnName("municipality_code").HasMaxLength(7);
        builder.Property(showcase => showcase.MainNicheId).HasColumnName("main_niche_id").HasMaxLength(64);
        builder.HasOne<Municipality>().WithMany().HasForeignKey(showcase => showcase.MunicipalityCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(showcase => showcase.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(showcase => showcase.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.Property(showcase => showcase.FirstPublishedAt).HasColumnName("first_published_at");
        builder.Property(showcase => showcase.PublishedAt).HasColumnName("published_at");
        builder.HasIndex(showcase => showcase.AccountId).IsUnique().HasDatabaseName(AccountIndex);
        builder.OwnsMany(showcase => showcase.Networks, network =>
        {
            network.ToTable("showcase_networks");
            network.WithOwner().HasForeignKey("ShowcaseId");
            network.Property<Guid>("ShowcaseId").HasColumnName("showcase_id");
            network.Property(item => item.Network).HasColumnName("network").HasMaxLength(9);
            network.Property(item => item.Handle).HasColumnName("handle").HasMaxLength(30).IsRequired();
            network.Property(item => item.DeclaredFollowers).HasColumnName("declared_followers");
            network.Property(item => item.UpdatedAt).HasColumnName("updated_at");
            network.HasKey("ShowcaseId", nameof(ShowcaseNetwork.Network));
        });
        builder.Navigation(showcase => showcase.Networks).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.OwnsMany(showcase => showcase.Niches, niche =>
        {
            niche.ToTable("showcase_niches");
            niche.WithOwner().HasForeignKey("ShowcaseId");
            niche.Property<Guid>("ShowcaseId").HasColumnName("showcase_id");
            niche.Property(item => item.NicheId).HasColumnName("niche_id").HasMaxLength(64);
            niche.HasKey("ShowcaseId", nameof(ShowcaseNiche.NicheId));
            niche.HasOne<Niche>().WithMany().HasForeignKey(item => item.NicheId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(showcase => showcase.Niches).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.OwnsMany(showcase => showcase.Packages, package =>
        {
            package.ToTable("showcase_packages");
            package.WithOwner().HasForeignKey("ShowcaseId");
            package.Property<Guid>("ShowcaseId").HasColumnName("showcase_id");
            package.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
            package.HasKey("ShowcaseId", nameof(ShowcasePackage.Id));
            package.Property(item => item.Title).HasColumnName("title").IsRequired();
            package.Property(item => item.Network).HasColumnName("network").HasMaxLength(9).IsRequired();
            package.Property(item => item.Description).HasColumnName("description").IsRequired();
            package.Property(item => item.PriceInCents).HasColumnName("price_in_cents");
            package.Property(item => item.IsActive).HasColumnName("is_active");
            package.Property(item => item.CreationOrder).HasColumnName("creation_order");
        });
        builder.Navigation(showcase => showcase.Packages).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(showcase => showcase.Size);
        builder.Ignore(showcase => showcase.FollowersInRange);
        builder.Ignore(showcase => showcase.Missing);
        builder.Ignore(showcase => showcase.Events);
    }
}
