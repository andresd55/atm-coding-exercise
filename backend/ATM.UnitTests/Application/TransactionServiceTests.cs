using ATM.Application.Exceptions;
using ATM.Application.Services;
using ATM.Domain.Entities;
using ATM.Domain.Enums;
using ATM.Domain.Exceptions;

namespace ATM.UnitTests.Application;

public sealed class TransactionServiceTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);

    private readonly Account _checking = new(Guid.NewGuid(), "Checking", 100m);
    private readonly Account _savings = new(Guid.NewGuid(), "Savings", 50m);
    private readonly FakeTransactionRepository _transactions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly TransactionService _service;

    public TransactionServiceTests()
    {
        _service = new TransactionService(
            new FakeAccountRepository(_checking, _savings),
            _transactions,
            _unitOfWork,
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Deposit_UpdatesBalanceAndPersistsOneTransaction()
    {
        var result = await _service.DepositAsync(_checking.Id, 25m);

        Assert.Equal(125m, _checking.Balance);
        Assert.Single(_transactions.Added);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(TransactionType.Deposit, result.Type);
        Assert.Equal(25m, result.Amount);
        Assert.Equal(_checking.Id, result.DestinationAccountId);
        Assert.Equal(Now, result.CreatedAtUtc);
    }

    [Fact]
    public async Task Transfer_UpdatesBothBalancesWithASingleTransaction()
    {
        var result = await _service.TransferAsync(_checking.Id, _savings.Id, 30m);

        Assert.Equal(70m, _checking.Balance);
        Assert.Equal(80m, _savings.Balance);
        Assert.Single(_transactions.Added);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(TransactionType.Transfer, result.Type);
        Assert.Equal(_checking.Id, result.SourceAccountId);
        Assert.Equal(_savings.Id, result.DestinationAccountId);
    }

    [Fact]
    public async Task FailedOperation_DoesNotRecordTransactionOrSave()
    {
        await Assert.ThrowsAsync<DomainException>(
            () => _service.WithdrawAsync(_checking.Id, 100.01m));
        await Assert.ThrowsAsync<DomainException>(
            () => _service.TransferAsync(_checking.Id, _checking.Id, 10m));
        await Assert.ThrowsAsync<DomainException>(
            () => _service.DepositAsync(_checking.Id, 0m));

        Assert.Empty(_transactions.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Equal(100m, _checking.Balance);
    }

    [Fact]
    public async Task MissingAccount_IsReportedBeforeAnyChange()
    {
        var missingId = Guid.NewGuid();

        await Assert.ThrowsAsync<AccountNotFoundException>(
            () => _service.DepositAsync(missingId, 10m));
        await Assert.ThrowsAsync<AccountNotFoundException>(
            () => _service.DepositAsync(Guid.Empty, 10m));
        await Assert.ThrowsAsync<AccountNotFoundException>(
            () => _service.TransferAsync(_checking.Id, missingId, 10m));
        await Assert.ThrowsAsync<AccountNotFoundException>(
            () => _service.TransferAsync(missingId, _checking.Id, 10m));

        Assert.Empty(_transactions.Added);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Equal(100m, _checking.Balance);
    }

    [Fact]
    public async Task GetHistory_ReturnsMappedTransactions()
    {
        _transactions.History.Add(_checking.Deposit(10m, Now));

        var history = await _service.GetHistoryAsync(_checking.Id);

        var item = Assert.Single(history);
        Assert.Equal(TransactionType.Deposit, item.Type);
    }

    [Fact]
    public async Task GetHistory_RejectsUnknownAccount()
    {
        await Assert.ThrowsAsync<AccountNotFoundException>(
            () => _service.GetHistoryAsync(Guid.NewGuid()));
    }
}
