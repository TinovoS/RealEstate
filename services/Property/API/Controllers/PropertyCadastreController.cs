using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Property.Api.Models.Properties;
using Property.Api.Services.Properties;
using Property.Api.Utilities;
using Property.Core.Entities;
using Property.Core.Exceptions;
using RealEstate.Common.Authentication;

namespace Property.Api.Controllers;

/// <summary>The cadastre check: the representing broker records it, the seller and the broker see it.</summary>
[ApiController]
[Authorize(Roles = $"{RealEstateRoles.Seller},{RealEstateRoles.Broker}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class PropertyCadastreController(PropertyCadastreService propertyCadastreService) : ControllerBase
{
    private const long MaxRequestBytes = DocumentFileRules.MaxSizeBytes + (64 * 1024);

    private Guid UserId => User.GetUserId() ?? throw new InvalidOperationException("The token has no user id.");

    /// <summary>Returns the cadastre check to the seller or the representing broker.</summary>
    [HttpGet("properties/{id:guid}/cadastre")]
    [ProducesResponseType<PropertyCadastreCheckResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCadastreCheck(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var property = await propertyCadastreService.GetPropertyAsync(UserId, id, cancellationToken);

            return property.CadastreCheck is null
                ? Problem(statusCode: StatusCodes.Status404NotFound, title: "The broker has not checked the cadastre yet.")
                : Ok(PropertyCadastreCheckResponse.FromProperty(property));
        }
        catch (PropertyNotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }

    /// <summary>The representing broker records or corrects the cadastre check, while the property is Represented.</summary>
    [HttpPut("properties/{id:guid}/cadastre")]
    [Authorize(Roles = RealEstateRoles.Broker)]
    [ProducesResponseType<PropertyCadastreCheckResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordCadastreCheck(
        Guid id,
        PropertyCadastreCheckRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var property = await propertyCadastreService.RecordCheckAsync(UserId, id, request.ToDetails(), cancellationToken);
            return Ok(PropertyCadastreCheckResponse.FromProperty(property));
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

    /// <summary>The representing broker uploads the power of attorney: one PDF, JPEG or PNG file of at most 5 MB.</summary>
    [HttpPut("properties/{id:guid}/cadastre/power-of-attorney")]
    [Authorize(Roles = RealEstateRoles.Broker)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<PropertyCadastreCheckResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> AttachPowerOfAttorney(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            await using var content = file.OpenReadStream();
            var property = await propertyCadastreService.AttachPowerOfAttorneyAsync(UserId, id, content, file.FileName, cancellationToken);
            return Ok(PropertyCadastreCheckResponse.FromProperty(property));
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

    /// <summary>Returns the power of attorney file to the seller or the representing broker.</summary>
    [HttpGet("properties/{id:guid}/cadastre/power-of-attorney")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPowerOfAttorney(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var (content, contentType) = await propertyCadastreService.OpenPowerOfAttorneyAsync(UserId, id, cancellationToken);

            // The browser must use the type we detected, never guess another one from the content.
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(content, contentType);
        }
        catch (PropertyNotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }
}
