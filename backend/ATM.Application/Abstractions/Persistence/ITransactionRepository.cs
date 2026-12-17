using ATM.Domain.Entities;

namespace ATM.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    void Add(Transaction transaction);

    Task<IReadOnlyList<Transaction>> GetByAccountIdAsync(
        Guid accountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}