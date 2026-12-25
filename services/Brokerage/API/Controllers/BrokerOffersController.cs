using Brokerage.App.DTOs;
using Brokerage.App.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Common.Authentication;

namespace Brokerage.Api.Controllers;

/// <summary>
/// A broker's own offers (ticket BR-2). Only the Broker role; another broker's offer answers 404.
/// Errors: 400 broken rules (by field), 404 not found, 409 a second active offer, a broker already chosen, or not active any more.
/// </summary>
[ApiController]
[Route("broker-offers")]
[Authorize(Roles = RealEstateRoles.Broker)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class BrokerOffersController(IBrokerOfferService brokerOffers) : ControllerBase
{
    /// <summary>Sends an offer for a property open for brokers. One active offer per property.</summary>
    [HttpPost]
    [ProducesResponseType<BrokerOfferResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateBrokerOfferRequest request, CancellationToken cancellationToken)
    {
        var created = await brokerOffers.CreateAsync(BrokerId, User.FindFirstValue(RealEstateClaims.Name), request, cancellationToken);

        return CreatedAtAction(nameof(GetMine), new { id = created.Id }, created);
    }

    /// <summary>My offers, newest first, in every status.</summary>
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<BrokerOfferResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<BrokerOfferResponse>> ListMine(CancellationToken cancellationToken) =>
        await brokerOffers.ListMineAsync(BrokerId, cancellationToken);

    /// <summary>One of my offers.</summary>
    [HttpGet("mine/{id:guid}")]
    [ProducesResponseType<BrokerOfferResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<BrokerOfferResponse> GetMine(Guid id, CancellationToken cancellationToken) =>
        await brokerOffers.GetMineAsync(BrokerId, id, cancellationToken);

    /// <summary>Takes an active offer back.</summary>
    [HttpPost("{id:guid}/withdraw")]
    [ProducesResponseType<BrokerOfferResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<BrokerOfferResponse> Withdraw(Guid id, CancellationToken cancellationToken) =>
        await brokerOffers.WithdrawAsync(BrokerId, id, cancellationToken);

    // [Authorize] guarantees a valid token; Identity always puts a GUID in "sub".
    private Guid BrokerId => User.GetUserId()
        ?? throw new InvalidOperationException("The token has no valid 'sub' claim.");
}
