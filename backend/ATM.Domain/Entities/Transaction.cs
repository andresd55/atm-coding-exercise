using ATM.Domain.Enums;

namespace ATM.Domain.Entities;

public sealed class Transaction
{
    public Guid Id { get; private set; }

    public TransactionType Type { get; private set; }

    public decimal Amount { get; private set; }

    public Guid? SourceAccountId { get; private set; }

    public Guid? DestinationAccountId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Transaction()
    {
    }

    // Only Account creates transactions, after it has validated the operation.
    internal static Transaction CreateDeposit(
        Guid destinationAccountId,
        decimal amount,
        DateTimeOffset createdAtUtc) =>
        Create(TransactionType.Deposit, amount, null, destinationAccountId, createdAtUtc);

    internal static Transaction CreateWithdrawal(
        Guid sourceAccountId,
        decimal amount,
        DateTimeOffset createdAtUtc) =>
        Create(TransactionType.Withdrawal, amount, sourceAccountId, null, createdAtUtc);

    internal static Transaction CreateTransfer(
        Guid sourceAccountId,
        Guid destinationAccountId,
        decimal amount,
        DateTimeOffset createdAtUtc) =>
        Create(
            TransactionType.Transfer,
            amount,
            sourceAccountId,
            destinationAccountId,
            createdAtUtc);

    private static Transaction Create(
        TransactionType type,
        decimal amount,
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        DateTimeOffset createdAtUtc) =>
        new()
        {
            Id = Guid.CreateVersion7(createdAtUtc),
            Type = type,
            Amount = amount,
            SourceAccountId = sourceAccountId,
            DestinationAccountId = destinationAccountId,
            CreatedAtUtc = createdAtUtc
        };
}
