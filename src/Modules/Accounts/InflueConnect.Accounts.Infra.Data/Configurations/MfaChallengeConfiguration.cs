using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class MfaChallengeConfiguration : IEntityTypeConfiguration<MfaChallenge>
{
    public void Configure(EntityTypeBuilder<MfaChallenge> builder)
    {
        builder.ToTable("mfa_challenges");
        builder.HasKey(challenge => challenge.Id);
        builder.Property(challenge => challenge.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(challenge => challenge.AccountId).HasColumnName("account_id");
        builder.Property(challenge => challenge.Hash).HasColumnName("hash").HasMaxLength(64).IsRequired();
        builder.Property(challenge => challenge.ExpiresAt).HasColumnName("expires_at");
        builder.Property(challenge => challenge.Attempts).HasColumnName("attempts");
        builder.Property(challenge => challenge.EnrollmentStarted).HasColumnName("enrollment_started");
        builder.Property(challenge => challenge.UsedAt).HasColumnName("used_at");
        builder.HasIndex(challenge => challenge.Hash).IsUnique();
        builder.HasOne<Account>().WithMany().HasForeignKey(challenge => challenge.AccountId);
    }
}
