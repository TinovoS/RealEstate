using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Property.App.DTOs;
using Property.App.Services;
using Property.Core.Entities;
using RealEstate.Common.Authentication;

namespace Property.Api.Controllers;

/// <summary>
/// The images of a property (tickets PR-4, PR-6). The seller who owns it manages them while Draft, the broker who
/// represents it while Represented (the other one gets 409, anyone else 404);
/// <c>GET</c> serves a file to whoever may see the property (a draft only to its seller,
/// OpenForBrokers also to brokers, from Represented on to everyone).
/// </summary>
[ApiController]
[Route("properties/{propertyId:guid}/images")]
[Authorize(Roles = $"{RealEstateRoles.Seller},{RealEstateRoles.Broker}")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
public sealed class PropertyImagesController(IPropertyImageService images) : ControllerBase
{
    // The 5 MB file plus room for the multipart headers.
    private const long MaxRequestBytes = ImageFileRules.MaxSizeBytes + (64 * 1024);

    /// <summary>Uploads one image (form field <c>file</c>, JPEG or PNG, at most 5 MB, at most 10 per property).</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType<PropertyImageResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Upload(Guid propertyId, IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var image = await images.UploadAsync(UserId, propertyId, new ImageFile(content, file.FileName), cancellationToken);

        return Created(image.Url, image);
    }

    /// <summary>The image file. No token needed once the property is public.</summary>
    [HttpGet("{imageId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid propertyId, Guid imageId, CancellationToken cancellationToken)
    {
        var isBroker = User.GetRole() == RealEstateRoles.Broker;
        var (content, contentType) = await images.OpenAsync(propertyId, imageId, User.GetUserId(), isBroker, cancellationToken);

        // The browser must use the type we detected, never guess another one from the content.
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, contentType);
    }

    /// <summary>Deletes an image. If it was the cover, the first remaining image becomes the cover.</summary>
    [HttpDelete("{imageId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid propertyId, Guid imageId, CancellationToken cancellationToken)
    {
        await images.DeleteAsync(UserId, propertyId, imageId, cancellationToken);

        return NoContent();
    }

    /// <summary>Makes this image the cover of the listing.</summary>
    [HttpPost("{imageId:guid}/cover")]
    [ProducesResponseType<IReadOnlyList<PropertyImageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IReadOnlyList<PropertyImageResponse>> SetCover(Guid propertyId, Guid imageId, CancellationToken cancellationToken) =>
        await images.SetCoverAsync(UserId, propertyId, imageId, cancellationToken);

    /// <summary>Puts the images in a new order (every image id exactly once).</summary>
    [HttpPut("order")]
    [ProducesResponseType<IReadOnlyList<PropertyImageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IReadOnlyList<PropertyImageResponse>> Reorder(
        Guid propertyId, ReorderImagesRequest request, CancellationToken cancellationToken) =>
        await images.ReorderAsync(UserId, propertyId, request, cancellationToken);

    // [Authorize] guarantees a valid token; Identity always puts a GUID in "sub".
    private Guid UserId => User.GetUserId()
        ?? throw new InvalidOperationException("The token has no valid 'sub' claim.");
}
