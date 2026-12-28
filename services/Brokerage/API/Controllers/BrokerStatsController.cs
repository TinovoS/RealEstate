using Brokerage.Api.Models.Brokers;
using Brokerage.Api.Services.Brokers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brokerage.Api.Controllers;

/// <summary>Broker stats for every signed-in user, so that a seller can compare brokers.</summary>
[ApiController]
[Authorize]
public sealed class BrokerStatsController(BrokerStatsService brokerStatsService) : ControllerBase
{
    /// <summary>Returns the broker's contracts, sales and conversion.</summary>
    [HttpGet("brokerage/brokers/{id:guid}/stats")]
    [ProducesResponseType<BrokerStatsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<BrokerStatsResponse> GetBrokerStats(Guid id, CancellationToken cancellationToken)
    {
        return await brokerStatsService.GetBrokerStatsAsync(id, cancellationToken);
    }
}
