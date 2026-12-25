using Brokerage.Core.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Brokerage.Api.Errors;

/// <summary>
/// Turns the domain exceptions into ProblemDetails answers, so controllers stay free of try/catch:
/// broken rules → 400 with errors by field, not found → 404, not allowed now or changed in the meantime → 409.
/// Any other exception goes on to the default handler (500 without details).
/// </summary>
internal sealed class BrokerageExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var result = exception switch
        {
            BusinessRuleViolationException violation => Results.ValidationProblem(
                violation.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                title: "One or more fields are invalid."),
            OpenPropertyNotFoundException notOpen => Results.Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Property not open for brokers.", detail: notOpen.Message),
            BrokerOfferNotFoundException notFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Offer not found.", detail: notFound.Message),
            ContractNotFoundException contractNotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Contract not found.", detail: contractNotFound.Message),
            BrokerOfferConflictException conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Not allowed now.", detail: conflict.Message),
            BrokerOfferConcurrencyException concurrency => Results.Problem(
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
