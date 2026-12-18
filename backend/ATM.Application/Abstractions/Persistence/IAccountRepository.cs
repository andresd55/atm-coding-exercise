using ATM.Domain.Entities;

namespace ATM.Application.Abstractions.Persistence;

public interface IAccountRepository
{
    Task<Account?> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Account>> GetAllAsync(
        CancellationToken cancellationToken = default);
}
