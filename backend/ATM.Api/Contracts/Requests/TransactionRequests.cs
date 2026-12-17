namespace ATM.Api.Contracts.Requests;

public sealed record DepositRequest(
    Guid AccountId,
    decimal Amount);

public sealed record WithdrawRequest(
    Guid AccountId,
    decimal Amount);

public sealed record TransferRequest(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount);