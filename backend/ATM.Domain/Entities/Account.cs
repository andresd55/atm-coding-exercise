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

    public void Deposit(decimal amount)
    {
        MoneyRules.ValidatePositiveAmount(amount);

        var resultingBalance = Balance + amount;
        MoneyRules.ValidateResultingBalance(resultingBalance);

        Balance = resultingBalance;
    }

    public void Withdraw(decimal amount)
    {
        MoneyRules.ValidatePositiveAmount(amount);

        if (amount > Balance)
        {
            throw new DomainException("Insufficient funds.");
        }

        Balance -= amount;
    }

    public void TransferTo(Account destination, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(destination);

        if (destination.Id == Id)
        {
            throw new DomainException(
                "Source and destination accounts must be different.");
        }

        MoneyRules.ValidatePositiveAmount(amount);

        if (amount > Balance)
        {
            throw new DomainException("Insufficient funds.");
        }

        var resultingDestinationBalance = destination.Balance + amount;
        MoneyRules.ValidateResultingBalance(resultingDestinationBalance);

        Balance -= amount;
        destination.Balance = resultingDestinationBalance;
    }
}