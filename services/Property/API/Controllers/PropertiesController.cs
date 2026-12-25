using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Property.App.DTOs;
using Property.App.Services;
using RealEstate.Common.Authentication;

namespace Property.Api.Controllers;

/// <summary>
/// Reading properties (ticket PR-5): the public list and detail for everyone, also without signing in,
/// and the list of properties open for offers for brokers. No answer here ever has the seller, the exact
/// address or the seller's expected price.
/// </summary>
[ApiController]
[Route("properties")]
public sealed class PropertiesController(IPropertyQueryService queries) : ControllerBase
{
    /// <summary>
    /// The public list: Represented, Listed and Sold properties, 20 per page.
    /// Filters: <c>city</c>, <c>municipality</c>, <c>type</c>, <c>minPrice</c>, <c>maxPrice</c>, <c>minAreaM2</c>,
    /// <c>maxAreaM2</c>, <c>minRooms</c>, <c>maxRooms</c>; <c>sort</c> and <c>page</c>.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResponse<PropertyCardResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<PagedResponse<PropertyCardResponse>> Search([FromQuery] PropertySearchRequest request, CancellationToken cancellationToken) =>
        await queries.SearchPublicAsync(request, cancellationToken);

    /// <summary>Properties open for broker offers, with the same filters (they have no price yet). Brokers only.</summary>
    [HttpGet("open-for-brokers")]
    [Authorize(Roles = RealEstateRoles.Broker)]
    [ProducesResponseType<PagedResponse<PropertyCardResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<PagedResponse<PropertyCardResponse>> SearchOpenForBrokers(
        [FromQuery] PropertySearchRequest request, CancellationToken cancellationToken) =>
        await queries.SearchOpenForBrokersAsync(request, cancellationToken);

    /// <summary>
    /// One property with its gallery. Everyone sees public properties; brokers also those open for offers;
    /// the seller also their own drafts. Otherwise 404.
    /// </summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<PublicPropertyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<PublicPropertyResponse> Get(Guid id, CancellationToken cancellationToken) =>
        await queries.GetAsync(id, User.GetUserId(), User.GetRole() == RealEstateRoles.Broker, cancellationToken);
}
