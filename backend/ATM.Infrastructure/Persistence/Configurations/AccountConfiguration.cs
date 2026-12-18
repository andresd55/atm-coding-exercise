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

        // The exercise has exactly two predefined accounts; seeding through the
        // migration keeps it repeatable and never resets existing balances.
        builder.HasData(
            new { Id = SeedData.CheckingAccountId, Name = "Checking", Balance = 0m },
            new { Id = SeedData.SavingsAccountId, Name = "Savings", Balance = 0m });
    }
}
