using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.DTOs.Forecast;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class ForecastController(IForecastService forecastService) : ApiControllerBase
{
    [HttpGet("month")]
    public async Task<ActionResult<ForecastMonthResponse>> GetMonth(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await forecastService.GetMonthForecastAsync(userId, cancellationToken);
        return Ok(response);
    }

    [HttpGet("daily")]
    public async Task<ActionResult<IReadOnlyCollection<ForecastDailyPoint>>> GetDaily(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var response = await forecastService.GetDailyForecastAsync(userId, cancellationToken);
        return Ok(response);
    }
}
