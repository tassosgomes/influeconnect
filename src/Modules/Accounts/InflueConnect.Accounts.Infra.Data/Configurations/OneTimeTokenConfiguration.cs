using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class OneTimeTokenConfiguration : IEntityTypeConfiguration<OneTimeToken>
{
    public void Configure(EntityTypeBuilder<OneTimeToken> builder)
    {
        builder.ToTable("one_time_tokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(token => token.AccountId).HasColumnName("account_id");
        builder.Property(token => token.Purpose).HasColumnName("purpose").HasMaxLength(32).IsRequired();
        builder.Property(token => token.Hash).HasColumnName("hash").HasMaxLength(64).IsRequired();
        builder.Property(token => token.ExpiresAt).HasColumnName("expires_at");
        builder.Property(token => token.UsedAt).HasColumnName("used_at");
        builder.Property(token => token.ReplacedAt).HasColumnName("replaced_at");
        builder.HasOne<Account>().WithMany().HasForeignKey(token => token.AccountId);
        builder.HasIndex(token => new { token.Purpose, token.Hash }).IsUnique();
        builder.HasIndex(token => new { token.AccountId, token.Purpose }).IsUnique()
            .HasFilter("used_at IS NULL AND replaced_at IS NULL");
    }
}
