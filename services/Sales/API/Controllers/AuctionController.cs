using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Common.Authentication;
using Sales.Api.Models.Auctions;
using Sales.Api.Services.Auctions;
using Sales.Core.Exceptions;

namespace Sales.Api.Controllers;

/// <summary>Auctions.</summary>
[ApiController]
public sealed class AuctionController(AuctionService auctionService, AuctionBidService auctionBidService) : ControllerBase
{
    private Guid UserId => User.GetUserId() ?? throw new InvalidOperationException("The token has no user id.");

    /// <summary>Opens an auction for a property that the broker represents.</summary>
    [HttpPost("auctions")]
    [Authorize(Roles = RealEstateRoles.Broker)]
    [ProducesResponseType<AuctionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> OpenAuction(AuctionOpenRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var auction = await auctionService.OpenAsync(
                UserId,
                request.PropertyId,
                request.StartingPrice,
                request.MinimumStep,
                cancellationToken);

            return StatusCode(StatusCodes.Status201Created, AuctionResponse.FromAuction(auction));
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

    /// <summary>Returns the bids of an auction, the highest first. Buyers do not see who placed them.</summary>
    [HttpGet("auctions/{id:guid}/bids")]
    [Authorize(Roles = RealEstateRoles.Buyer)]
    [ProducesResponseType<IEnumerable<AuctionBidResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBids(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var bids = await auctionBidService.GetByAuctionAsync(id, cancellationToken);

            return Ok(bids.Select(AuctionBidResponse.FromBid));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }
}
