using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class EmailDeliveryConfiguration : IEntityTypeConfiguration<EmailDelivery>
{
    public void Configure(EntityTypeBuilder<EmailDelivery> builder)
    {
        builder.ToTable("email_deliveries");
        builder.HasKey(delivery => delivery.EventId);
        builder.Property(delivery => delivery.EventId).HasColumnName("event_id").ValueGeneratedNever();
    }
}
