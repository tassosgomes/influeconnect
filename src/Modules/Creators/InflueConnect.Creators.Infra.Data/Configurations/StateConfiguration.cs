using InflueConnect.Creators.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Creators.Infra.Data.Configurations;

internal sealed class StateConfiguration : IEntityTypeConfiguration<State>
{
    public void Configure(EntityTypeBuilder<State> builder)
    {
        builder.ToTable("states");
        builder.HasKey(state => state.Code);
        builder.Property(state => state.Code).HasColumnName("code").HasMaxLength(2);
        builder.Property(state => state.Name).HasColumnName("name").IsRequired();
    }
}
