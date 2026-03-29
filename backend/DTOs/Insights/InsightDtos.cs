namespace PersonalFinanceTracker.Api.DTOs.Insights;

public sealed record HealthScoreBreakdown(
    decimal SavingsRateScore,
    decimal ExpenseStabilityScore,
    decimal BudgetAdherenceScore,
    decimal CashBufferScore
);

public sealed record HealthScoreResponse(
    decimal Score,
    HealthScoreBreakdown Breakdown,
    IReadOnlyCollection<string> Suggestions
);

public sealed record InsightItem(
    string Type,
    string Title,
    string Message,
    string Severity
);
