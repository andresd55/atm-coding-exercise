namespace ATM.Application.DTOs.Accounts;

public sealed record AccountDto(
    Guid Id,
    string Name,
    decimal Balance);