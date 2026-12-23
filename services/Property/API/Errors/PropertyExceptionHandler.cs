using Microsoft.AspNetCore.Diagnostics;
using Property.Core.Exceptions;

namespace Property.Api.Errors;

/// <summary>
/// Turns the domain exceptions into ProblemDetails answers, so controllers stay free of try/catch:
/// broken rules → 400 with errors by field, not found → 404, wrong status or changed in the meantime → 409.
/// Any other exception goes on to the default handler (500 without details).
/// </summary>
internal sealed class PropertyExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var result = exception switch
        {
            BusinessRuleViolationException violation => Results.ValidationProblem(
                violation.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                title: "One or more fields are invalid."),
            PropertyNotFoundException notFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Property not found.", detail: notFound.Message),
            PropertyImageNotFoundException imageNotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Image not found.", detail: imageNotFound.Message),
            PropertyStatusConflictException conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Not allowed in the current status.", detail: conflict.Message),
            PropertyConcurrencyException concurrency => Results.Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Changed in the meantime.", detail: concurrency.Message),
            _ => null,
        };

        if (result is null)
        {
            return false;
        }

        await result.ExecuteAsync(httpContext);
        return true;
    }
}
