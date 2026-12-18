using System.Net;
using ATM.Application.Abstractions.Persistence;
using ATM.Application.Exceptions;
using ATM.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ATM.IntegrationTests;

public sealed class FailureHandlingTests : IDisposable
{
    private readonly AtmApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task StaleWrite_IsRejectedAndRollsBackItsTransactionRecord()
    {
        var client = new AtmClient(_factory.CreateClient());
        (await client.DepositAsync(AtmClient.CheckingId, 100m)).EnsureSuccessStatusCode();

        using var firstScope = _factory.Services.CreateScope();
        using var secondScope = _factory.Services.CreateScope();
        var first = await PrepareWithdrawalAsync(firstScope, 60m);
        var second = await PrepareWithdrawalAsync(secondScope, 60m);

        await first();
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => second());

        Assert.Equal(40m, await client.GetBalanceAsync(AtmClient.CheckingId));
        var withdrawals = (await client.GetHistoryAsync(AtmClient.CheckingId))
            .Count(transaction => transaction.Type == TransactionType.Withdrawal);
        Assert.Equal(1, withdrawals);
    }

    public static TheoryData<Exception, HttpStatusCode> KnownFailures => new()
    {
        { new ConcurrencyConflictException(new Exception()), HttpStatusCode.Conflict },
        {
            new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge),
            HttpStatusCode.RequestEntityTooLarge
        },
    };

    [Theory]
    [MemberData(nameof(KnownFailures))]
    public async Task KnownFailures_AreMappedToTheirHttpStatus(Exception failure, HttpStatusCode expected)
    {
        using var factory = CreateFactoryFailingWith(failure);
        var client = new AtmClient(factory.CreateClient());

        var response = await client.DepositAsync(AtmClient.CheckingId, 10m);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task UnexpectedFailure_ReturnsGenericProblemWithoutInternalDetails()
    {
        using var factory = CreateFactoryFailingWith(new InvalidOperationException("secret internals"));
        var client = new AtmClient(factory.CreateClient());

        var response = await client.DepositAsync(AtmClient.CheckingId, 10m);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret internals", body);
        var problem = await AtmClient.ReadAsync<ProblemDetails>(response);
        Assert.Equal(500, problem!.Status);
    }

    // Loads the account and applies the withdrawal in memory; the returned
    // action persists it, so two scopes can hold the same stale balance.
    private static async Task<Func<Task>> PrepareWithdrawalAsync(IServiceScope scope, decimal amount)
    {
        var accounts = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        var account = await accounts.GetRequiredByIdAsync(AtmClient.CheckingId);
        var transaction = account.Withdraw(amount, time.GetUtcNow());

        return async () =>
        {
            transactions.Add(transaction);
            await unitOfWork.SaveChangesAsync();
        };
    }

    private WebApplicationFactory<Program> CreateFactoryFailingWith(Exception exception) =>
        _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped<IUnitOfWork>(_ => new FailingUnitOfWork(exception))));

    private sealed class FailingUnitOfWork(Exception exception) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw exception;
    }
}
