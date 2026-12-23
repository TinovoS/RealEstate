using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Property.App.DTOs;
using Property.App.Services;
using RealEstate.Common.Authentication;

namespace Property.Api.Controllers;

/// <summary>
/// The seller's own properties (ticket PR-3). Only the Seller role; a property of another seller answers 404.
/// Errors: 400 broken rules (by field), 404 not found, 409 wrong status or changed in the meantime.
/// </summary>
[ApiController]
[Route("properties")]
[Authorize(Roles = RealEstateRoles.Seller)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class SellerPropertiesController(ISellerPropertyService sellerProperties) : ControllerBase
{
    /// <summary>Creates a property in Draft.</summary>
    [HttpPost]
    [ProducesResponseType<SellerPropertyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(PropertyDetailsRequest request, CancellationToken cancellationToken)
    {
        var created = await sellerProperties.CreateAsync(SellerId, request, cancellationToken);

        return CreatedAtAction(nameof(GetMine), new { id = created.Id }, created);
    }

    /// <summary>My properties, newest first, in every status.</summary>
    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<SellerPropertyResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<SellerPropertyResponse>> ListMine(CancellationToken cancellationToken) =>
        await sellerProperties.ListMineAsync(SellerId, cancellationToken);

    /// <summary>One of my properties, with the private fields.</summary>
    [HttpGet("mine/{id:guid}")]
    [ProducesResponseType<SellerPropertyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<SellerPropertyResponse> GetMine(Guid id, CancellationToken cancellationToken) =>
        await sellerProperties.GetMineAsync(SellerId, id, cancellationToken);

    /// <summary>Replaces the details. Only while Draft.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<SellerPropertyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<SellerPropertyResponse> Update(Guid id, PropertyDetailsRequest request, CancellationToken cancellationToken) =>
        await sellerProperties.UpdateAsync(SellerId, id, request, cancellationToken);

    /// <summary>Deletes the property. Only while Draft.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sellerProperties.DeleteAsync(SellerId, id, cancellationToken);

        return NoContent();
    }

    /// <summary>"Publish to brokers": Draft → OpenForBrokers. Brokers can then send offers.</summary>
    [HttpPost("{id:guid}/open-for-brokers")]
    [ProducesResponseType<SellerPropertyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<SellerPropertyResponse> OpenForBrokers(Guid id, CancellationToken cancellationToken) =>
        await sellerProperties.OpenForBrokersAsync(SellerId, id, cancellationToken);

    // [Authorize] guarantees a valid token; Identity always puts a GUID in "sub".
    private Guid SellerId => User.GetUserId()
        ?? throw new InvalidOperationException("The token has no valid 'sub' claim.");
}
