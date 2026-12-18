using System.Net;
using ATM.Application.DTOs.Transactions;
using ATM.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace ATM.IntegrationTests;

public sealed class AtmApiTests : IDisposable
{
    private readonly AtmApiFactory _factory = new();
    private readonly AtmClient _client;

    public AtmApiTests()
    {
        _client = new AtmClient(_factory.CreateClient());
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Accounts_AreSeededWithZeroBalance()
    {
        var accounts = await _client.GetAccountsAsync();

        Assert.Equal(
            [AtmClient.CheckingId, AtmClient.SavingsId],
            accounts.Select(account => account.Id).Order());
        Assert.All(accounts, account => Assert.Equal(0m, account.Balance));
    }

    [Fact]
    public async Task DepositWithdrawAndTransfer_UpdateBalancesAndRecordHistoryNewestFirst()
    {
        (await _client.DepositAsync(AtmClient.CheckingId, 100.00m)).EnsureSuccessStatusCode();
        (await _client.WithdrawAsync(AtmClient.CheckingId, 30.25m)).EnsureSuccessStatusCode();
        var transferResponse = await _client.TransferAsync(
            AtmClient.CheckingId,
            AtmClient.SavingsId,
            20m);
        transferResponse.EnsureSuccessStatusCode();

        Assert.Equal(49.75m, await _client.GetBalanceAsync(AtmClient.CheckingId));
        Assert.Equal(20m, await _client.GetBalanceAsync(AtmClient.SavingsId));

        Assert.Contains("\"type\":\"Transfer\"", await transferResponse.Content.ReadAsStringAsync());
        var transfer = await AtmClient.ReadAsync<TransactionDto>(transferResponse);

        var checkingHistory = await _client.GetHistoryAsync(AtmClient.CheckingId);
        Assert.Equal(
            [TransactionType.Transfer, TransactionType.Withdrawal, TransactionType.Deposit],
            checkingHistory.Select(transaction => transaction.Type));

        // A transfer is a single record shared by both accounts.
        var received = Assert.Single(await _client.GetHistoryAsync(AtmClient.SavingsId));
        Assert.Equal(transfer!.Id, received.Id);
        Assert.Equal(AtmClient.CheckingId, received.SourceAccountId);
        Assert.Equal(AtmClient.SavingsId, received.DestinationAccountId);
    }

    [Fact]
    public async Task InvalidOperations_ReturnProblemDetailsAndLeaveStateUnchanged()
    {
        (await _client.DepositAsync(AtmClient.CheckingId, 50m)).EnsureSuccessStatusCode();

        var failures = new[]
        {
            await _client.WithdrawAsync(AtmClient.CheckingId, 50.01m),
            await _client.DepositAsync(AtmClient.CheckingId, 10.005m),
            await _client.TransferAsync(AtmClient.CheckingId, AtmClient.CheckingId, 10m),
            await _client.TransferAsync(AtmClient.CheckingId, AtmClient.SavingsId, 50.01m),
        };

        foreach (var response in failures)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            var problem = await AtmClient.ReadAsync<ProblemDetails>(response);
            Assert.False(string.IsNullOrWhiteSpace(problem!.Detail));
        }

        Assert.Equal(50m, await _client.GetBalanceAsync(AtmClient.CheckingId));
        Assert.Equal(0m, await _client.GetBalanceAsync(AtmClient.SavingsId));
        Assert.Single(await _client.GetHistoryAsync(AtmClient.CheckingId));
        Assert.Empty(await _client.GetHistoryAsync(AtmClient.SavingsId));
    }

    [Fact]
    public async Task UnknownOrEmptyAccounts_Return404WithoutChangingState()
    {
        (await _client.DepositAsync(AtmClient.CheckingId, 50m)).EnsureSuccessStatusCode();

        var responses = new[]
        {
            await _client.GetAsync($"/api/accounts/{Guid.NewGuid()}"),
            await _client.GetAsync($"/api/accounts/{Guid.NewGuid()}/transactions"),
            await _client.DepositAsync(Guid.Empty, 10m),
            await _client.TransferAsync(AtmClient.CheckingId, Guid.NewGuid(), 10m),
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(50m, await _client.GetBalanceAsync(AtmClient.CheckingId));
        Assert.Single(await _client.GetHistoryAsync(AtmClient.CheckingId));
    }

    [Theory]
    [InlineData("/api/transactions/deposit")]
    [InlineData("/api/transactions/transfer")]
    public async Task MissingRequiredFields_ReturnBadRequestInsteadOfDefaulting(string url)
    {
        var response = await _client.PostJsonAsync(url, "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task History_ReturnsTheLatest50TransactionsNewestFirst()
    {
        for (var amount = 1; amount <= 51; amount++)
        {
            (await _client.DepositAsync(AtmClient.CheckingId, amount)).EnsureSuccessStatusCode();
        }

        var history = await _client.GetHistoryAsync(AtmClient.CheckingId);

        Assert.Equal(50, history.Count);
        Assert.Equal(51m, history[0].Amount);
        Assert.Equal(2m, history[^1].Amount);
    }

    [Fact]
    public async Task Amounts_AreStoredExactly()
    {
        (await _client.DepositAsync(AtmClient.CheckingId, 0.10m)).EnsureSuccessStatusCode();
        (await _client.DepositAsync(AtmClient.CheckingId, 0.20m)).EnsureSuccessStatusCode();
        (await _client.DepositAsync(AtmClient.CheckingId, 1234567890123.45m)).EnsureSuccessStatusCode();

        Assert.Equal(1234567890123.75m, await _client.GetBalanceAsync(AtmClient.CheckingId));
    }

    [Fact]
    public async Task ConcurrentWithdrawals_NeverOverdrawAndOnlySuccessfulOnesAreRecorded()
    {
        (await _client.DepositAsync(AtmClient.CheckingId, 100m)).EnsureSuccessStatusCode();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 10)
                .Select(_ => _client.WithdrawAsync(AtmClient.CheckingId, 30m)));

        var succeeded = responses.Count(response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(
            responses,
            response => Assert.Contains(
                response.StatusCode,
                new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest, HttpStatusCode.Conflict }));
        Assert.InRange(succeeded, 1, 3);

        var balance = await _client.GetBalanceAsync(AtmClient.CheckingId);
        Assert.Equal(100m - (30m * succeeded), balance);
        Assert.True(balance >= 0m);

        var withdrawals = (await _client.GetHistoryAsync(AtmClient.CheckingId))
            .Count(transaction => transaction.Type == TransactionType.Withdrawal);
        Assert.Equal(succeeded, withdrawals);
    }

    [Fact]
    public async Task RestartingTheApplication_KeepsExistingDataAndDoesNotDuplicateSeed()
    {
        var path = Path.Combine(Path.GetTempPath(), $"atm-tests-{Guid.NewGuid():N}.db");

        try
        {
            using (var first = new AtmApiFactory(path))
            {
                var client = new AtmClient(first.CreateClient());
                (await client.DepositAsync(AtmClient.CheckingId, 75m)).EnsureSuccessStatusCode();
            }

            using var second = new AtmApiFactory(path);
            var restarted = new AtmClient(second.CreateClient());

            Assert.Equal(75m, await restarted.GetBalanceAsync(AtmClient.CheckingId));
            Assert.Single(await restarted.GetHistoryAsync(AtmClient.CheckingId));

            var accounts = await restarted.GetAccountsAsync();
            Assert.Equal(2, accounts.Count);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
