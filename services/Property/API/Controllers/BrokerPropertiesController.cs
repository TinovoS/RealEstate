using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Property.App.DTOs;
using Property.App.Services;
using RealEstate.Common.Authentication;

namespace Property.Api.Controllers;

/// <summary>
/// The properties a broker represents (ticket PR-6). Only the Broker role; another broker's property answers 404.
/// From Represented on the broker runs the listing and the seller only sees it.
/// </summary>
[ApiController]
[Route("properties")]
[Authorize(Roles = RealEstateRoles.Broker)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class BrokerPropertiesController(IBrokerPropertyService brokerProperties) : ControllerBase
{
    /// <summary>The properties I represent, newest contract first.</summary>
    [HttpGet("represented")]
    [ProducesResponseType<IReadOnlyList<BrokerPropertyResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<BrokerPropertyResponse>> ListRepresented(CancellationToken cancellationToken) =>
        await brokerProperties.ListRepresentedAsync(BrokerId, cancellationToken);

    /// <summary>One property I represent, with the address.</summary>
    [HttpGet("represented/{id:guid}")]
    [ProducesResponseType<BrokerPropertyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<BrokerPropertyResponse> GetRepresented(Guid id, CancellationToken cancellationToken) =>
        await brokerProperties.GetRepresentedAsync(BrokerId, id, cancellationToken);

    /// <summary>Replaces the listing's details (same body as the seller's form; <c>expectedPrice</c> is ignored). Only while Represented.</summary>
    [HttpPut("{id:guid}/listing")]
    [ProducesResponseType<BrokerPropertyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<BrokerPropertyResponse> UpdateListing(Guid id, PropertyDetailsRequest request, CancellationToken cancellationToken) =>
        await brokerProperties.UpdateListingAsync(BrokerId, id, request, cancellationToken);

    // [Authorize] guarantees a valid token; Identity always puts a GUID in "sub".
    private Guid BrokerId => User.GetUserId()
        ?? throw new InvalidOperationException("The token has no valid 'sub' claim.");
}
