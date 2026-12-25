using Brokerage.App.DTOs;
using Brokerage.App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstate.Common.Authentication;

namespace Brokerage.Api.Controllers;

/// <summary>
/// The representation contract (ticket BR-4). The broker confirms the accepted offer; the seller and the broker
/// see their contracts. A contract the user is not a party to answers 404.
/// </summary>
[ApiController]
[Route("contracts")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class ContractsController(IContractService contracts) : ControllerBase
{
    /// <summary>The broker confirms the offer the seller accepted; publishes <c>BrokerContractSigned</c>.</summary>
    [HttpPost]
    [Authorize(Roles = RealEstateRoles.Broker)]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sign(SignContractRequest request, CancellationToken cancellationToken)
    {
        var email = User.GetEmail() ?? throw new InvalidOperationException("The token has no 'email' claim.");
        var signed = await contracts.SignAsync(UserId, email, request, cancellationToken);

        return CreatedAtAction(nameof(GetMine), new { id = signed.Id }, signed);
    }

    /// <summary>My contracts (as the seller or the broker), newest first.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = $"{RealEstateRoles.Seller},{RealEstateRoles.Broker}")]
    [ProducesResponseType<IReadOnlyList<ContractResponse>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ContractResponse>> ListMine(CancellationToken cancellationToken) =>
        await contracts.ListMineAsync(UserId, cancellationToken);

    /// <summary>One of my contracts.</summary>
    [HttpGet("mine/{id:guid}")]
    [Authorize(Roles = $"{RealEstateRoles.Seller},{RealEstateRoles.Broker}")]
    [ProducesResponseType<ContractResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ContractResponse> GetMine(Guid id, CancellationToken cancellationToken) =>
        await contracts.GetMineAsync(UserId, id, cancellationToken);

    // [Authorize] guarantees a valid token; Identity always puts a GUID in "sub".
    private Guid UserId => User.GetUserId()
        ?? throw new InvalidOperationException("The token has no valid 'sub' claim.");
}
