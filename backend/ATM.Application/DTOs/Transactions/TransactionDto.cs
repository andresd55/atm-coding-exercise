using ATM.Domain.Enums;

namespace ATM.Application.DTOs.Transactions;

public sealed record TransactionDto(
    Guid Id,
    TransactionType Type,
    decimal Amount,
    Guid? SourceAccountId,
    Guid? DestinationAccountId,
    DateTimeOffset CreatedAtUtc);