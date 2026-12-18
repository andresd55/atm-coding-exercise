using ATM.Domain.Exceptions;
using ATM.Domain.Rules;

namespace ATM.Domain.Entities;

public sealed class Account
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public decimal Balance { get; private set; }

    private Account()
    {
    }

    public Account(Guid id, string name, decimal initialBalance)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Account ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Account name cannot be empty.");
        }

        MoneyRules.ValidateNonNegativeAmount(initialBalance);

        Id = id;
        Name = name.Trim();
        Balance = initialBalance;
    }

    public Transaction Deposit(decimal amount, DateTimeOffset occurredAtUtc)
    {
        MoneyRules.ValidatePositiveAmount(amount);

        var resultingBalance = Balance + amount;
        MoneyRules.ValidateResultingBalance(resultingBalance);

        Balance = resultingBalance;

        return Transaction.CreateDeposit(Id, amount, occurredAtUtc);
    }

    public Transaction Withdraw(decimal amount, DateTimeOffset occurredAtUtc)
    {
        MoneyRules.ValidatePositiveAmount(amount);
        EnsureSufficientFunds(amount);

        Balance -= amount;

        return Transaction.CreateWithdrawal(Id, amount, occurredAtUtc);
    }

    public Transaction TransferTo(
        Account destination,
        decimal amount,
        DateTimeOffset occurredAtUtc)
    {
        ArgumentNullException.ThrowIfNull(destination);

        if (destination.Id == Id)
        {
            throw new DomainException(
                "Source and destination accounts must be different.");
        }

        MoneyRules.ValidatePositiveAmount(amount);
        EnsureSufficientFunds(amount);

        var resultingDestinationBalance = destination.Balance + amount;
        MoneyRules.ValidateResultingBalance(resultingDestinationBalance);

        Balance -= amount;
        destination.Balance = resultingDestinationBalance;

        return Transaction.CreateTransfer(Id, destination.Id, amount, occurredAtUtc);
    }

    private void EnsureSufficientFunds(decimal amount)
    {
        if (amount > Balance)
        {
            throw new DomainException("Insufficient funds.");
        }
    }
}
