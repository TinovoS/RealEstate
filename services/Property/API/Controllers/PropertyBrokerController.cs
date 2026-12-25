using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Property.Api.Models.Properties;
using Property.Api.Services.Properties;
using Property.Api.Utilities;
using Property.App.DTOs;
using Property.Core.Exceptions;
using RealEstate.Common.Authentication;

namespace Property.Api.Controllers;

/// <summary>Properties of the signed-in broker.</summary>
[ApiController]
[Authorize(Roles = RealEstateRoles.Broker)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class PropertyBrokerController(PropertyBrokerService propertyBrokerService) : ControllerBase
{
    private Guid BrokerId => User.GetUserId() ?? throw new InvalidOperationException("The token has no user id.");

    /// <summary>Returns the properties of the broker, newest contract first.</summary>
    [HttpGet("properties/represented")]
    [ProducesResponseType<IReadOnlyList<PropertyBrokerResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRepresentedProperties(CancellationToken cancellationToken)
    {
        var properties = await propertyBrokerService.GetRepresentedPropertiesAsync(BrokerId, cancellationToken);
        return Ok(properties.Select(PropertyBrokerResponse.FromProperty));
    }

    /// <summary>Returns one property of the broker.</summary>
    [HttpGet("properties/represented/{id:guid}")]
    [ProducesResponseType<PropertyBrokerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRepresentedProperty(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var property = await propertyBrokerService.GetRepresentedPropertyAsync(BrokerId, id, cancellationToken);
            return Ok(PropertyBrokerResponse.FromProperty(property));
        }
        catch (PropertyNotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }

    /// <summary>Replaces the listing. It ignores the expected price.</summary>
    [HttpPut("properties/{id:guid}/listing")]
    [ProducesResponseType<PropertyBrokerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateListing(
        Guid id,
        PropertyDetailsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var property = await propertyBrokerService.UpdateListingAsync(BrokerId, id, request, cancellationToken);
            return Ok(PropertyBrokerResponse.FromProperty(property));
        }
        catch (BusinessRuleViolationException exception)
        {
            ModelState.AddModelErrors(exception.Errors);
            return ValidationProblem(ModelState);
        }
        catch (PropertyNotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
        catch (Exception exception) when (exception is PropertyStatusConflictException or PropertyConcurrencyException)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
    }
}
