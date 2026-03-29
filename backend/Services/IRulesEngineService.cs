using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public interface IRulesEngineService
{
    Task ApplyRulesAsync(Guid userId, FinanceTransaction transaction, CancellationToken cancellationToken = default);
}
