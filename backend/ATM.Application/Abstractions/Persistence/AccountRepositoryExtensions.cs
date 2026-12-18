using ATM.Application.Exceptions;
using ATM.Domain.Entities;

namespace ATM.Application.Abstractions.Persistence;

public static class AccountRepositoryExtensions
{
    public static async Task<Account> GetRequiredByIdAsync(
        this IAccountRepository repository,
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        return await repository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new AccountNotFoundException(accountId);
    }
}
