namespace ATM.Api.Contracts.Requests;

// `required` makes a missing field a 400 instead of silently defaulting it.
public sealed record AccountAmountRequest
{
    public required Guid AccountId { get; init; }

    public required decimal Amount { get; init; }
}

public sealed record TransferRequest
{
    public required Guid SourceAccountId { get; init; }

    public required Guid DestinationAccountId { get; init; }

    public required decimal Amount { get; init; }
}
