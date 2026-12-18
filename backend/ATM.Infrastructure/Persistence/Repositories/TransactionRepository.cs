using ATM.Application.Abstractions.Persistence;
using ATM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence.Repositories;

public sealed class TransactionRepository : ITransactionRepository
{
    private readonly ATMDbContext _dbContext;

    public TransactionRepository(ATMDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Transaction transaction)
    {
        _dbContext.Transactions.Add(transaction);
    }

    public async Task<IReadOnlyList<Transaction>> GetLatestByAccountIdAsync(
        Guid accountId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Transactions
            .AsNoTracking()
            .Where(transaction =>
                transaction.SourceAccountId == accountId ||
                transaction.DestinationAccountId == accountId)
            .OrderByDescending(transaction => transaction.CreatedAtUtc)
            .ThenByDescending(transaction => transaction.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
