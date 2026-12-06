using InflueConnect.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InflueConnect.Accounts.Infra.Data.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");
        builder.HasKey(account => account.Id);
        builder.Property(account => account.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(account => account.Role).HasColumnName("role").HasMaxLength(16).IsRequired();
        builder.Property(account => account.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
        builder.Property(account => account.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Property(account => account.CreatedAt).HasColumnName("created_at");
        builder.Property(account => account.EmailConfirmed).HasColumnName("email_confirmed");
        builder.Property(account => account.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        builder.HasMany(account => account.TermsAcceptances).WithOne().HasForeignKey("account_id").IsRequired();
        builder.Ignore(account => account.Events);
    }
}
