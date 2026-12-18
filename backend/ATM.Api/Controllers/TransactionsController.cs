using ATM.Api.Contracts.Requests;
using ATM.Application.DTOs.Transactions;
using ATM.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
public sealed class TransactionsController : ControllerBase
{
    private readonly TransactionService _transactionService;

    public TransactionsController(TransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpPost("deposit")]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TransactionDto>> Deposit(
        [FromBody] AccountAmountRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await _transactionService.DepositAsync(
            request.AccountId,
            request.Amount,
            cancellationToken);

        return Ok(transaction);
    }

    [HttpPost("withdraw")]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TransactionDto>> Withdraw(
        [FromBody] AccountAmountRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await _transactionService.WithdrawAsync(
            request.AccountId,
            request.Amount,
            cancellationToken);

        return Ok(transaction);
    }

    [HttpPost("transfer")]
    [ProducesResponseType<TransactionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TransactionDto>> Transfer(
        [FromBody] TransferRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await _transactionService.TransferAsync(
            request.SourceAccountId,
            request.DestinationAccountId,
            request.Amount,
            cancellationToken);

        return Ok(transaction);
    }
}
