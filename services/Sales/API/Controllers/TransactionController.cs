using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Common.Authentication;
using Sales.Api.Models.Transactions;
using Sales.Api.Services.Transactions;
using Sales.Core.Entities.Transactions;
using Sales.Core.Exceptions;

namespace Sales.Api.Controllers;

/// <summary>Agreements between brokers and chosen buyers.</summary>
[ApiController]
public sealed class TransactionController(TransactionService transactionService) : ControllerBase
{
    private const string Participants = $"{RealEstateRoles.Broker},{RealEstateRoles.Buyer}";

    private Guid UserId => User.GetUserId() ?? throw new InvalidOperationException("The token has no user id.");

    private string UserEmail => User.GetEmail() ?? throw new InvalidOperationException("The token has no email.");

    /// <summary>Returns the transactions of the caller, the newest first.</summary>
    [HttpGet("transactions")]
    [Authorize(Roles = Participants)]
    [ProducesResponseType<IEnumerable<TransactionResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTransactions(CancellationToken cancellationToken)
    {
        var transactions = await transactionService.GetByUserAsync(UserId, cancellationToken);

        return Ok(transactions.Select(TransactionResponse.FromTransaction));
    }

    /// <summary>Returns only the status to the seller of the property, never the price.</summary>
    [HttpGet("transactions/property/{propertyId:guid}/status")]
    [Authorize(Roles = RealEstateRoles.Seller)]
    [ProducesResponseType<TransactionStatus>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatus(Guid propertyId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await transactionService.GetStatusForSellerAsync(UserId, propertyId, cancellationToken));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }

    /// <summary>Says "Yes" for the caller. After two "Yes", both sides get the contact of the other by email.</summary>
    [HttpPost("transactions/{id:guid}/accept")]
    [Authorize(Roles = Participants)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await transactionService.AcceptAsync(UserId, UserEmail, id, cancellationToken);

            return Ok(TransactionResponse.FromTransaction(transaction));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
    }

    /// <summary>Says "No" for the caller. The broker can then choose another buyer.</summary>
    [HttpPost("transactions/{id:guid}/decline")]
    [Authorize(Roles = Participants)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Decline(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await transactionService.DeclineAsync(UserId, id, cancellationToken);

            return Ok(TransactionResponse.FromTransaction(transaction));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
    }

    /// <summary>Saves the answer of the caller about the sale: <c>"Sold"</c>, <c>"InProgress"</c> or <c>"Failed"</c>.</summary>
    [HttpPost("transactions/{id:guid}/outcome")]
    [Authorize(Roles = Participants)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordOutcome(
        Guid id,
        [FromBody, EnumDataType(typeof(TransactionOutcome))] TransactionOutcome outcome,
        CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await transactionService.RecordOutcomeAsync(UserId, id, outcome, cancellationToken);

            return Ok(TransactionResponse.FromTransaction(transaction));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
    }
}
