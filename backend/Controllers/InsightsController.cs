using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.DTOs.Insights;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class InsightsController(IInsightsService insightsService) : ApiControllerBase
{
    [HttpGet("health-score")]
    public async Task<ActionResult<HealthScoreResponse>> GetHealthScore(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await insightsService.GetHealthScoreAsync(userId, cancellationToken);
        return Ok(response);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<InsightItem>>> GetInsights(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await insightsService.GetInsightsAsync(userId, cancellationToken);
        return Ok(response);
    }
}
