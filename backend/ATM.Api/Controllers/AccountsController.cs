using ATM.Application.DTOs.Accounts;
using ATM.Application.DTOs.Transactions;
using ATM.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace ATM.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController : ControllerBase
{
    private readonly AccountService _accountService;
    private readonly TransactionService _transactionService;

    public AccountsController(
        AccountService accountService,
        TransactionService transactionService)
    {
        _accountService = accountService;
        _transactionService = transactionService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<AccountDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AccountDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var accounts = await _accountService.GetAllAsync(cancellationToken);

        return Ok(accounts);
    }

    [HttpGet("{accountId:guid}")]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> GetById(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var account = await _accountService.GetByIdAsync(
            accountId,
            cancellationToken);

        return Ok(account);
    }

    [HttpGet("{accountId:guid}/transactions")]
    [ProducesResponseType(
        typeof(IReadOnlyList<TransactionDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> GetTransactions(
        Guid accountId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var transactions = await _transactionService.GetHistoryAsync(
            accountId,
            pageNumber,
            pageSize,
            cancellationToken);

        return Ok(transactions);
    }
}