using ATM.Application.Abstractions.Persistence;
using ATM.Application.DTOs.Accounts;
using ATM.Application.Exceptions;

namespace ATM.Application.Services;

public sealed class AccountService
{
    private readonly IAccountRepository _accountRepository;

    public AccountService(IAccountRepository accountRepository)
    {
        _accountRepository = accountRepository;
    }

    public async Task<IReadOnlyList<AccountDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var accounts = await _accountRepository.GetAllAsync(
            cancellationToken);

        return accounts
            .Select(account => new AccountDto(
                account.Id,
                account.Name,
                account.Balance))
            .ToList();
    }

    public async Task<AccountDto> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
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

        return new AccountDto(
            account.Id,
            account.Name,
            account.Balance);
    }
}