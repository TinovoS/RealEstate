using Brokerage.App.DTOs;
using Brokerage.App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Common.Authentication;

namespace Brokerage.Api.Controllers;

/// <summary>
/// The seller chooses a broker (ticket BR-3). Only the Seller role; another seller's property or offer answers 404.
/// Errors: 404 not found, 409 the offer is not active, a broker was already chosen, or something changed at the same moment.
/// </summary>
[ApiController]
[Route("broker-offers")]
[Authorize(Roles = RealEstateRoles.Seller)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class SellerOffersController(ISellerOfferService sellerOffers) : ControllerBase
{
    /// <summary>The offers for one of my properties: the accepted one first, then active ones, highest amount first.</summary>
    [HttpGet("property/{propertyId:guid}")]
    [ProducesResponseType<PropertyOffersResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<PropertyOffersResponse> ListForProperty(Guid propertyId, CancellationToken cancellationToken) =>
        await sellerOffers.ListForPropertyAsync(SellerId, propertyId, cancellationToken);

    /// <summary>Accepts an offer; the other active offers for the property are rejected.</summary>
    [HttpPost("{id:guid}/accept")]
    [ProducesResponseType<PropertyOffersResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<PropertyOffersResponse> Accept(Guid id, CancellationToken cancellationToken) =>
        await sellerOffers.AcceptAsync(SellerId, SellerEmail, id, cancellationToken);

    // [Authorize] guarantees a valid token; Identity always puts a GUID in "sub" and the address in "email".
    private Guid SellerId => User.GetUserId()
        ?? throw new InvalidOperationException("The token has no valid 'sub' claim.");

    private string SellerEmail => User.GetEmail()
        ?? throw new InvalidOperationException("The token has no 'email' claim.");
}
