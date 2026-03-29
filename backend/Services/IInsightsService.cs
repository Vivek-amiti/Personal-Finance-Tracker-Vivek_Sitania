using PersonalFinanceTracker.Api.DTOs.Insights;

namespace PersonalFinanceTracker.Api.Services;

public interface IInsightsService
{
    Task<HealthScoreResponse> GetHealthScoreAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<InsightItem>> GetInsightsAsync(Guid userId, CancellationToken cancellationToken = default);
}
