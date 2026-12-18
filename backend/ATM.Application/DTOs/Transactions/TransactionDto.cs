using ATM.Domain.Entities;
using ATM.Domain.Enums;

namespace ATM.Application.DTOs.Transactions;

public sealed record TransactionDto(
    Guid Id,
    TransactionType Type,
    decimal Amount,
    Guid? SourceAccountId,
    Guid? DestinationAccountId,
    DateTimeOffset CreatedAtUtc)
{
    public static TransactionDto From(Transaction transaction) =>
        new(
            transaction.Id,
            transaction.Type,
            transaction.Amount,
            transaction.SourceAccountId,
            transaction.DestinationAccountId,
            transaction.CreatedAtUtc);
}
