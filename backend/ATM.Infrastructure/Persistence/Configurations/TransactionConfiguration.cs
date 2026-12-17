using ATM.Domain.Entities;
using ATM.Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ATM.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration
    : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable(
            "Transactions",
            table => table.HasCheckConstraint(
                "CK_Transactions_ValidData",
                """
                ("Amount" > 0)
                AND
                (
                    ("Type" = 1
                        AND "SourceAccountId" IS NULL
                        AND "DestinationAccountId" IS NOT NULL)
                    OR
                    ("Type" = 2
                        AND "SourceAccountId" IS NOT NULL
                        AND "DestinationAccountId" IS NULL)
                    OR
                    ("Type" = 3
                        AND "SourceAccountId" IS NOT NULL
                        AND "DestinationAccountId" IS NOT NULL
                        AND "SourceAccountId" <> "DestinationAccountId")
                )
                """));

        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Id)
            .ValueGeneratedNever();

        builder.Property(transaction => transaction.Type)
            .IsRequired();

        builder.Property(transaction => transaction.Amount)
            .HasConversion<MoneyToCentsConverter>()
            .HasColumnType("INTEGER")
            .IsRequired();

        builder.Property(transaction => transaction.CreatedAtUtc)
            .HasConversion(
                timestamp => timestamp.UtcTicks,
                ticks => new DateTimeOffset(ticks, TimeSpan.Zero))
            .HasColumnType("INTEGER")
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(transaction => transaction.SourceAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(transaction => transaction.DestinationAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(transaction => new
            {
                transaction.SourceAccountId,
                transaction.CreatedAtUtc,
                transaction.Id
            })
            .IsDescending(false, true, true);

        builder.HasIndex(transaction => new
            {
                transaction.DestinationAccountId,
                transaction.CreatedAtUtc,
                transaction.Id
            })
            .IsDescending(false, true, true);
    }
}