using ATM.Application.Abstractions.Persistence;
using ATM.Application.DTOs.Transactions;
using ATM.Domain.Entities;

namespace ATM.Application.Services;

public sealed class TransactionService
{
    private const int HistoryLimit = 50;

    private readonly IAccountRepository _accountRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public TransactionService(
        IAccountRepository accountRepository,
        ITransactionRepository transactionRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _accountRepository = accountRepository;
        _transactionRepository = transactionRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<TransactionDto> DepositAsync(
        Guid accountId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var account = await _accountRepository.GetRequiredByIdAsync(
            accountId,
            cancellationToken);

        var transaction = account.Deposit(amount, _timeProvider.GetUtcNow());

        return await SaveAsync(transaction, cancellationToken);
    }

    public async Task<TransactionDto> WithdrawAsync(
        Guid accountId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var account = await _accountRepository.GetRequiredByIdAsync(
            accountId,
            cancellationToken);

        var transaction = account.Withdraw(amount, _timeProvider.GetUtcNow());

        return await SaveAsync(transaction, cancellationToken);
    }

    public async Task<TransactionDto> TransferAsync(
        Guid sourceAccountId,
        Guid destinationAccountId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var sourceAccount = await _accountRepository.GetRequiredByIdAsync(
            sourceAccountId,
            cancellationToken);

        var destinationAccount = await _accountRepository.GetRequiredByIdAsync(
            destinationAccountId,
            cancellationToken);

        var transaction = sourceAccount.TransferTo(
            destinationAccount,
            amount,
            _timeProvider.GetUtcNow());

        return await SaveAsync(transaction, cancellationToken);
    }

    public async Task<IReadOnlyList<TransactionDto>> GetHistoryAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        await _accountRepository.GetRequiredByIdAsync(
            accountId,
            cancellationToken);

        var transactions = await _transactionRepository.GetLatestByAccountIdAsync(
            accountId,
            HistoryLimit,
            cancellationToken);

        return transactions.Select(TransactionDto.From).ToList();
    }

    private async Task<TransactionDto> SaveAsync(
        Transaction transaction,
        CancellationToken cancellationToken)
    {
        _transactionRepository.Add(transaction);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return TransactionDto.From(transaction);
    }
}
