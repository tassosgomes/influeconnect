using InflueConnect.Creators.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class MunicipalityConfiguration : IEntityTypeConfiguration<Municipality>
{
    public void Configure(EntityTypeBuilder<Municipality> builder)
    {
        builder.ToTable("municipalities");
        builder.HasKey(municipality => municipality.Code);
        builder.Property(municipality => municipality.Code).HasColumnName("code").HasMaxLength(7);
        builder.Property(municipality => municipality.StateCode).HasColumnName("state_code").HasMaxLength(2);
        builder.Property(municipality => municipality.Name).HasColumnName("name").IsRequired();
        builder.HasOne<State>().WithMany().HasForeignKey(municipality => municipality.StateCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(municipality => municipality.StateCode).HasDatabaseName("ix_municipalities_state_code");
    }
}
