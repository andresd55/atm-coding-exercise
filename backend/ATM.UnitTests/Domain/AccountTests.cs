using ATM.Domain.Entities;
using ATM.Domain.Enums;
using ATM.Domain.Exceptions;

namespace ATM.UnitTests.Domain;

public sealed class AccountTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);

    public static TheoryData<decimal> InvalidAmounts => new()
    {
        0m,
        -1m,
        -0.01m,
        0.001m,
        10.005m,
    };

    private static Account CreateAccount(decimal balance = 100m) =>
        new(Guid.NewGuid(), "Checking", balance);

    [Fact]
    public void Constructor_RejectsInvalidState()
    {
        Assert.Throws<DomainException>(() => new Account(Guid.Empty, "Checking", 0m));
        Assert.Throws<DomainException>(() => new Account(Guid.NewGuid(), " ", 0m));
        Assert.Throws<DomainException>(() => new Account(Guid.NewGuid(), "Checking", -1m));
    }

    [Fact]
    public void Deposit_IncreasesBalanceAndReturnsDepositTransaction()
    {
        var account = CreateAccount(100m);

        var transaction = account.Deposit(25.50m, Now);

        Assert.Equal(125.50m, account.Balance);
        Assert.Equal(TransactionType.Deposit, transaction.Type);
        Assert.Equal(25.50m, transaction.Amount);
        Assert.Null(transaction.SourceAccountId);
        Assert.Equal(account.Id, transaction.DestinationAccountId);
        Assert.Equal(Now, transaction.CreatedAtUtc);
        Assert.NotEqual(Guid.Empty, transaction.Id);
    }

    [Fact]
    public void Withdraw_DecreasesBalanceAndReturnsWithdrawalTransaction()
    {
        var account = CreateAccount(100m);

        var transaction = account.Withdraw(40m, Now);

        Assert.Equal(60m, account.Balance);
        Assert.Equal(TransactionType.Withdrawal, transaction.Type);
        Assert.Equal(account.Id, transaction.SourceAccountId);
        Assert.Null(transaction.DestinationAccountId);
    }

    [Fact]
    public void Withdraw_AllowsWithdrawingTheEntireBalance()
    {
        var account = CreateAccount(100m);

        account.Withdraw(100m, Now);

        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Withdraw_RejectsInsufficientFundsAndKeepsBalance()
    {
        var account = CreateAccount(100m);

        var exception = Assert.Throws<DomainException>(
            () => account.Withdraw(100.01m, Now));

        Assert.Equal("Insufficient funds.", exception.Message);
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void TransferTo_MovesFundsAndReturnsSingleTransferTransaction()
    {
        var source = CreateAccount(100m);
        var destination = CreateAccount(10m);

        var transaction = source.TransferTo(destination, 30m, Now);

        Assert.Equal(70m, source.Balance);
        Assert.Equal(40m, destination.Balance);
        Assert.Equal(TransactionType.Transfer, transaction.Type);
        Assert.Equal(30m, transaction.Amount);
        Assert.Equal(source.Id, transaction.SourceAccountId);
        Assert.Equal(destination.Id, transaction.DestinationAccountId);
    }

    [Fact]
    public void TransferTo_RejectsSameAccount()
    {
        var account = CreateAccount(100m);

        Assert.Throws<DomainException>(() => account.TransferTo(account, 10m, Now));
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void TransferTo_RejectsInsufficientFundsWithoutChangingEitherBalance()
    {
        var source = CreateAccount(20m);
        var destination = CreateAccount(10m);

        Assert.Throws<DomainException>(() => source.TransferTo(destination, 20.01m, Now));

        Assert.Equal(20m, source.Balance);
        Assert.Equal(10m, destination.Balance);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void Operations_RejectInvalidAmountsAndKeepBalances(decimal amount)
    {
        var source = CreateAccount(100m);
        var destination = CreateAccount(100m);

        Assert.Throws<DomainException>(() => source.Deposit(amount, Now));
        Assert.Throws<DomainException>(() => source.Withdraw(amount, Now));
        Assert.Throws<DomainException>(() => source.TransferTo(destination, amount, Now));

        Assert.Equal(100m, source.Balance);
        Assert.Equal(100m, destination.Balance);
    }

    [Fact]
    public void Deposit_RejectsAmountsThatOverflowTheSupportedBalance()
    {
        var account = CreateAccount(long.MaxValue / 100m);

        Assert.Throws<DomainException>(() => account.Deposit(0.01m, Now));
        Assert.Equal(long.MaxValue / 100m, account.Balance);
    }

    [Fact]
    public void TransferTo_RejectsDestinationBalanceOverflowWithoutChangingSource()
    {
        var source = CreateAccount(100m);
        var destination = CreateAccount(long.MaxValue / 100m);

        Assert.Throws<DomainException>(() => source.TransferTo(destination, 1m, Now));

        Assert.Equal(100m, source.Balance);
    }
}
