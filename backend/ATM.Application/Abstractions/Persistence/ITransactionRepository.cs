using ATM.Domain.Entities;

namespace ATM.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<IReadOnlyList<Transaction>> GetLatestByAccountIdAsync(
        Guid accountId,
        int limit,
        CancellationToken cancellationToken = default);
}
