using ATM.Domain.Enums;
using ATM.Domain.Exceptions;
using ATM.Domain.Rules;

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

    public Transaction(
        Guid id,
        TransactionType type,
        decimal amount,
        Guid? sourceAccountId,
        Guid? destinationAccountId)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Transaction ID cannot be empty.");
        }

        MoneyRules.ValidatePositiveAmount(amount);

        ValidateAccountReferences(
            type,
            sourceAccountId,
            destinationAccountId);

        Id = id;
        Type = type;
        Amount = amount;
        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static void ValidateAccountReferences(
        TransactionType type,
        Guid? sourceAccountId,
        Guid? destinationAccountId)
    {
        switch (type)
        {
            case TransactionType.Deposit:
                if (sourceAccountId is not null ||
                    destinationAccountId is null ||
                    destinationAccountId == Guid.Empty)
                {
                    throw new DomainException(
                        "A deposit must have a destination account only.");
                }

                break;

            case TransactionType.Withdrawal:
                if (sourceAccountId is null ||
                    sourceAccountId == Guid.Empty ||
                    destinationAccountId is not null)
                {
                    throw new DomainException(
                        "A withdrawal must have a source account only.");
                }

                break;

            case TransactionType.Transfer:
                if (sourceAccountId is null ||
                    sourceAccountId == Guid.Empty ||
                    destinationAccountId is null ||
                    destinationAccountId == Guid.Empty ||
                    sourceAccountId == destinationAccountId)
                {
                    throw new DomainException(
                        "A transfer must have two different valid accounts.");
                }

                break;

            default:
                throw new DomainException("Invalid transaction type.");
        }
    }
}