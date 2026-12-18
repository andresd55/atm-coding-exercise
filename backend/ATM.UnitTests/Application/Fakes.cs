using ATM.Application.Abstractions.Persistence;
using ATM.Domain.Entities;

namespace ATM.UnitTests.Application;

internal sealed class FakeAccountRepository : IAccountRepository
{
    private readonly Dictionary<Guid, Account> _accounts;

    public FakeAccountRepository(params Account[] accounts)
    {
        _accounts = accounts.ToDictionary(account => account.Id);
    }

    public Task<Account?> GetByIdAsync(
        Guid accountId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.GetValueOrDefault(accountId));

    public Task<IReadOnlyList<Account>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Account>>(_accounts.Values.ToList());
}

internal sealed class FakeTransactionRepository : ITransactionRepository
{
    public List<Transaction> Added { get; } = [];

    public List<Transaction> History { get; } = [];

    public void Add(Transaction transaction) => Added.Add(transaction);

    public Task<IReadOnlyList<Transaction>> GetLatestByAccountIdAsync(
        Guid accountId,
        int limit,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Transaction>>(History);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;

        return Task.FromResult(1);
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}
