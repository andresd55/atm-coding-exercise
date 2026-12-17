using ATM.Application.Abstractions.Persistence;
using ATM.Application.DTOs.Transactions;
using ATM.Application.Exceptions;
using ATM.Domain.Entities;
using ATM.Domain.Enums;

namespace ATM.Application.Services;

public sealed class TransactionService
{
    private const int MaxPageSize = 100;

    private readonly IAccountRepository _accountRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TransactionService(
        IAccountRepository accountRepository,
        ITransactionRepository transactionRepository,
        IUnitOfWork unitOfWork)
    {
        _accountRepository = accountRepository;
        _transactionRepository = transactionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<TransactionDto> DepositAsync(
        Guid accountId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var transaction = new Transaction(
            Guid.NewGuid(),
            TransactionType.Deposit,
            amount,
            null,
            accountId);

        var account = await GetRequiredAccountAsync(
            accountId,
            cancellationToken);

        account.Deposit(amount);

        _transactionRepository.Add(transaction);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(transaction);
    }

    public async Task<TransactionDto> WithdrawAsync(
        Guid accountId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var transaction = new Transaction(
            Guid.NewGuid(),
            TransactionType.Withdrawal,
            amount,
            accountId,
            null);

        var account = await GetRequiredAccountAsync(
            accountId,
            cancellationToken);

        account.Withdraw(amount);

        _transactionRepository.Add(transaction);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(transaction);
    }

    public async Task<TransactionDto> TransferAsync(
        Guid sourceAccountId,
        Guid destinationAccountId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        var transaction = new Transaction(
            Guid.NewGuid(),
            TransactionType.Transfer,
            amount,
            sourceAccountId,
            destinationAccountId);

        var sourceAccount = await GetRequiredAccountAsync(
            sourceAccountId,
            cancellationToken);

        var destinationAccount = await GetRequiredAccountAsync(
            destinationAccountId,
            cancellationToken);

        sourceAccount.TransferTo(destinationAccount, amount);

        _transactionRepository.Add(transaction);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(transaction);
    }

    public async Task<IReadOnlyList<TransactionDto>> GetHistoryAsync(
        Guid accountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ValidatePagination(pageNumber, pageSize);

        await GetRequiredAccountAsync(
            accountId,
            cancellationToken);

        var transactions =
            await _transactionRepository.GetByAccountIdAsync(
                accountId,
                pageNumber,
                pageSize,
                cancellationToken);

        return transactions
            .Select(MapToDto)
            .ToList();
    }

    private async Task<Account> GetRequiredAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException(
                "Account ID cannot be empty.",
                nameof(accountId));
        }

        var account = await _accountRepository.GetByIdAsync(
            accountId,
            cancellationToken);

        if (account is null)
        {
            throw new AccountNotFoundException(accountId);
        }

        return account;
    }

    private static void ValidatePagination(
        int pageNumber,
        int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Page number must be greater than zero.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                $"Page size must be between 1 and {MaxPageSize}.");
        }

        var offset = (long)(pageNumber - 1) * pageSize;

        if (offset > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "The requested page is too large.");
        }
    }

    private static TransactionDto MapToDto(
        Transaction transaction)
    {
        return new TransactionDto(
            transaction.Id,
            transaction.Type,
            transaction.Amount,
            transaction.SourceAccountId,
            transaction.DestinationAccountId,
            transaction.CreatedAtUtc);
    }
}