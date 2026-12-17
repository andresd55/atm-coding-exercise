using ATM.Application.Abstractions.Persistence;
using ATM.Domain.Entities;
using ATM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ATM.Infrastructure.Persistence.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly ATMDbContext _dbContext;

    public AccountRepository(ATMDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Account?> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Accounts
            .FirstOrDefaultAsync(
                account => account.Id == accountId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Account>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Accounts
            .AsNoTracking()
            .OrderBy(account => account.Name)
            .ThenBy(account => account.Id)
            .ToListAsync(cancellationToken);
    }
}