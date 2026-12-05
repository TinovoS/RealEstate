using Identity.Api.Models.Users;
using Identity.Api.Services.Users;
using Identity.Api.Utilities;
using Identity.Core.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Identity.Api.Controllers;

/// <summary>User profiles.</summary>
[ApiController]
[Authorize]
public sealed class UserProfileController(UserAccountService userAccountService) : ControllerBase
{
    /// <summary>Returns a user's profile, without email.</summary>
    [HttpGet("users/{id:guid}")]
    [ProducesResponseType<UserProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserProfile(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userAccount = await userAccountService.GetUserAccountAsync(id.ToString(), cancellationToken);
            return Ok(UserProfileResponse.FromUserAccount(userAccount));
        }
        catch (NotFoundException exception)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: exception.Message);
        }
    }

    /// <summary>Updates the given profile fields. Users can change only their own profile.</summary>
    [HttpPatch("users/{id:guid}")]
    [ProducesResponseType<UserProfileResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateUserProfile(
        Guid id,
        UserProfileUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (id != GetAuthenticatedUserId())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "You can change only your own profile.");
        }

        try
        {
            var userAccount = await userAccountService.UpdateProfileAsync(
                id.ToString(),
                request.FirstName,
                request.LastName,
                cancellationToken);

            return Ok(UserProfileResponse.FromUserAccount(userAccount));
        }
        catch (BusinessRuleViolationException exception)
        {
            ModelState.AddModelErrors(exception.Errors);
            return ValidationProblem(ModelState);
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

    /// <summary>Changes the password after it checks the current one. Users can change only their own password.</summary>
    [HttpPut("users/{id:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeUserPassword(
        Guid id,
        UserPasswordChangeRequest request,
        CancellationToken cancellationToken)
    {
        if (id != GetAuthenticatedUserId())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "You can change only your own password.");
        }

        try
        {
            await userAccountService.ChangePasswordAsync(
                id.ToString(),
                request.CurrentPassword,
                request.NewPassword,
                cancellationToken);

            return NoContent();
        }
        catch (BusinessRuleViolationException exception)
        {
            ModelState.AddModelErrors(exception.Errors);
            return ValidationProblem(ModelState);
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

    /// <summary>Signed-in user's id from the <c>sub</c> claim, or null when it is missing or not a GUID.</summary>
    private Guid? GetAuthenticatedUserId()
    {
        return Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId) ? userId : null;
    }
}
