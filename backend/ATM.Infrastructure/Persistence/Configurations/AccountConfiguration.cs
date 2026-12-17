using ATM.Domain.Entities;
using ATM.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATM.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable(
            "Accounts",
            table => table.HasCheckConstraint(
                "CK_Accounts_Balance_NonNegative",
                "\"Balance\" >= 0"));

        builder.HasKey(account => account.Id);

        builder.Property(account => account.Id)
            .ValueGeneratedNever();

        builder.Property(account => account.Name)
            .HasColumnType("TEXT")
            .IsRequired();

        builder.Property(account => account.Balance)
            .HasConversion<MoneyToCentsConverter>()
            .HasColumnType("INTEGER")
            .IsRequired()
            .IsConcurrencyToken();
    }
}