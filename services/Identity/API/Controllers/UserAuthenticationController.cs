using Identity.Api.Models.Users;
using Identity.Api.Services.Users;
using Identity.Api.Utilities;
using Identity.Core.Enums.Users;
using Identity.Core.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Controllers;

/// <summary>Registration and login.</summary>
[ApiController]
public sealed class UserAuthenticationController(UserAccountService userAccountService) : ControllerBase
{
    /// <summary>Creates an account.</summary>
    [HttpPost("auth/register")]
    [ProducesResponseType<UserRegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(UserRegistrationRequest request, CancellationToken cancellationToken)
    {
        var roleNames = Enum.GetNames<UserRole>();

        if (!roleNames.Contains(request.Role))
        {
            ModelState.AddModelError(nameof(request.Role), $"Role must be one of: {string.Join(", ", roleNames)}.");
            return ValidationProblem(ModelState);
        }

        try
        {
            var userAccount = await userAccountService.RegisterAsync(
                request.Email,
                request.Password,
                request.FirstName,
                request.LastName,
                Enum.Parse<UserRole>(request.Role),
                cancellationToken);

            return Created($"/users/{userAccount.Id}", UserRegistrationResponse.FromUserAccount(userAccount));
        }
        catch (BusinessRuleViolationException exception)
        {
            ModelState.AddModelErrors(exception.Errors);
            return ValidationProblem(ModelState);
        }
        catch (ConflictException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
    }

    /// <summary>Returns an access token and the signed-in user.</summary>
    [HttpPost("auth/login")]
    [ProducesResponseType<UserLoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(UserLoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await userAccountService.LoginAsync(request.Email, request.Password, cancellationToken));
        }
        catch (InvalidCredentialsException exception)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: exception.Message);
        }
    }
}
