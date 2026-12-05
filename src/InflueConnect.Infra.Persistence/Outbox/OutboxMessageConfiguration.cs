using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Infra.Persistence.Outbox;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("outbox_messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(m => m.Type)
            .HasColumnName("type")
            .HasMaxLength(OutboxMessage.TypeMaxLength)
            .IsRequired();

        builder.Property(m => m.Payload)
            .HasColumnName("payload")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(m => m.OccurredOn)
            .HasColumnName("occurred_on")
            .IsRequired();

        builder.Property(m => m.ProcessedOn)
            .HasColumnName("processed_on");

        builder.Property(m => m.Attempts)
            .HasColumnName("attempts")
            .IsRequired();

        builder.Property(m => m.LastError)
            .HasColumnName("last_error")
            .HasMaxLength(OutboxMessage.LastErrorMaxLength);

        builder.Property(m => m.TraceParent)
            .HasColumnName("trace_parent")
            .HasMaxLength(OutboxMessage.TraceParentMaxLength);

        builder.HasIndex(m => m.Id)
            .HasDatabaseName("ix_outbox_messages_pending")
            .HasFilter("processed_on IS NULL");
    }
}
