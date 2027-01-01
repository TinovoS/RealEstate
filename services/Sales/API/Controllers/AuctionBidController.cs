using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Common.Authentication;
using Sales.Api.Models.Auctions;
using Sales.Api.Models.Transactions;
using Sales.Api.Services.Auctions;
using Sales.Api.Services.Transactions;
using Sales.Core.Exceptions;

namespace Sales.Api.Controllers;

/// <summary>Bids of the buyers.</summary>
[ApiController]
public sealed class AuctionBidController(AuctionBidService auctionBidService, TransactionService transactionService)
    : ControllerBase
{
    private Guid UserId => User.GetUserId() ?? throw new InvalidOperationException("The token has no user id.");

    /// <summary>Places a bid in an open auction.</summary>
    [HttpPost("bids")]
    [Authorize(Roles = RealEstateRoles.Buyer)]
    [ProducesResponseType<AuctionBidResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PlaceBid(AuctionBidRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var bid = await auctionBidService.PlaceAsync(UserId, request.AuctionId, request.Amount, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, AuctionBidResponse.FromBid(bid, UserId));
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

    /// <summary>Chooses the buyer of a bid in a closed auction. It does not have to be the highest bid.</summary>
    [HttpPost("bids/{id:guid}/choose")]
    [Authorize(Roles = RealEstateRoles.Broker)]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChooseBuyer(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await transactionService.ChooseBuyerAsync(UserId, id, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, TransactionResponse.FromTransaction(transaction));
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
