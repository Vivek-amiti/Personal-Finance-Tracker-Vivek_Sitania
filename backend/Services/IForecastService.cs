using PersonalFinanceTracker.Api.DTOs.Forecast;

namespace PersonalFinanceTracker.Api.Services;

public interface IForecastService
{
    Task<ForecastMonthResponse> GetMonthForecastAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ForecastDailyPoint>> GetDailyForecastAsync(Guid userId, CancellationToken cancellationToken = default);
}
