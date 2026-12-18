using ATM.Application.Abstractions.Persistence;
using ATM.Application.DTOs.Accounts;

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

        return accounts.Select(AccountDto.From).ToList();
    }

    public async Task<AccountDto> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var account = await _accountRepository.GetRequiredByIdAsync(
            accountId,
            cancellationToken);

        return AccountDto.From(account);
    }
}
