using Microsoft.AspNetCore.Mvc;
using Notification.App.DTOs;
using Notification.App.Services;
using Notification.Core.Exceptions;

namespace Notification.Api.Controllers;

/// <summary>
/// Notifications for other services. Internal: the gateway has no route here, so browsers cannot call it.
/// </summary>
[ApiController]
public sealed class NotificationsController(INotificationService notificationService) : ControllerBase
{
    /// <summary>Sends one plain text email.</summary>
    [HttpPost("notifications/email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SendEmail(SendEmailRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await notificationService.SendEmailAsync(request, cancellationToken);
            return NoContent();
        }
        catch (BusinessRuleViolationException exception)
        {
            foreach (var (field, messages) in exception.Errors)
            {
                foreach (var message in messages)
                {
                    ModelState.AddModelError(field, message);
                }
            }

            return ValidationProblem(ModelState);
        }
        catch (EmailDeliveryException exception)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: exception.Message);
        }
    }
}
