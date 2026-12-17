using ATM.Api.Contracts.Requests;
using ATM.Application.DTOs.Transactions;
using ATM.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.Controllers;

[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController : ControllerBase
{
    private readonly TransactionService _transactionService;

    public TransactionsController(TransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    [HttpPost("deposit")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionDto>> Deposit(
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await _transactionService.DepositAsync(
            request.AccountId,
            request.Amount,
            cancellationToken);

        return Ok(transaction);
    }

    [HttpPost("withdraw")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransactionDto>> Withdraw(
        [FromBody] WithdrawRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await _transactionService.WithdrawAsync(
            request.AccountId,
            request.Amount,
            cancellationToken);

        return Ok(transaction);
    }

    [HttpPost("transfer")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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