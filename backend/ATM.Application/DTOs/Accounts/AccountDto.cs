using ATM.Domain.Entities;

namespace ATM.Application.DTOs.Accounts;

public sealed record AccountDto(
    Guid Id,
    string Name,
    decimal Balance)
{
    public static AccountDto From(Account account) =>
        new(account.Id, account.Name, account.Balance);
}
