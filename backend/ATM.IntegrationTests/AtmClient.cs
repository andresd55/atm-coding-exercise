using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ATM.Application.DTOs.Accounts;
using ATM.Application.DTOs.Transactions;

namespace ATM.IntegrationTests;

public sealed class AtmClient(HttpClient http)
{
    public static readonly Guid CheckingId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static readonly Guid SavingsId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

    public Task<HttpResponseMessage> DepositAsync(Guid accountId, decimal amount) =>
        http.PostAsJsonAsync("/api/transactions/deposit", new { accountId, amount });

    public Task<HttpResponseMessage> WithdrawAsync(Guid accountId, decimal amount) =>
        http.PostAsJsonAsync("/api/transactions/withdraw", new { accountId, amount });

    public Task<HttpResponseMessage> TransferAsync(
        Guid sourceAccountId,
        Guid destinationAccountId,
        decimal amount) =>
        http.PostAsJsonAsync(
            "/api/transactions/transfer",
            new { sourceAccountId, destinationAccountId, amount });

    public Task<HttpResponseMessage> PostJsonAsync(string url, string json) =>
        http.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

    public Task<HttpResponseMessage> GetAsync(string url) => http.GetAsync(url);

    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync()
    {
        var accounts = await http.GetFromJsonAsync<List<AccountDto>>(
            "/api/accounts",
            JsonOptions);

        return accounts!;
    }

    public async Task<decimal> GetBalanceAsync(Guid accountId)
    {
        var account = await http.GetFromJsonAsync<AccountDto>(
            $"/api/accounts/{accountId}",
            JsonOptions);

        return account!.Balance;
    }

    public async Task<IReadOnlyList<TransactionDto>> GetHistoryAsync(Guid accountId)
    {
        var history = await http.GetFromJsonAsync<List<TransactionDto>>(
            $"/api/accounts/{accountId}/transactions",
            JsonOptions);

        return history!;
    }

    public static Task<T?> ReadAsync<T>(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<T>(JsonOptions);
}
