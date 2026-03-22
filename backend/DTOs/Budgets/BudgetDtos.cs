namespace PersonalFinanceTracker.Api.DTOs.Budgets;

public sealed record BudgetRequest(
    Guid CategoryId,
    int Month,
    int Year,
    decimal Amount,
    int AlertThresholdPercent = 80
);

public sealed record BudgetResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    int Month,
    int Year,
    decimal Amount,
    int AlertThresholdPercent,
    decimal SpentAmount,
    decimal UsagePercent
);

public sealed record DuplicateBudgetResponse(
    int SourceBudgetCount,
    int CreatedCount,
    int SkippedCount
);
