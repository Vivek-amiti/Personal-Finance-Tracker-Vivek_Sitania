using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Reports;

public sealed record CategorySpendItem(Guid? CategoryId, string CategoryName, decimal TotalAmount);

public sealed record IncomeExpenseTrendItem(int Year, int Month, decimal Income, decimal Expense, decimal Net);

public sealed record AccountBalanceTrendItem(Guid AccountId, string AccountName, decimal Balance, DateOnly AsOfDate);

public sealed record SavingsProgressItem(
    Guid GoalId,
    string GoalName,
    decimal TargetAmount,
    decimal CurrentAmount,
    decimal ProgressPercent,
    GoalStatus Status,
    DateOnly? TargetDate
);

public sealed record SavingsRateTrendItem(int Year, int Month, decimal SavingsRate);

public sealed record CategoryTrendPoint(int Year, int Month, decimal Amount);

public sealed record CategoryTrendSeries(string CategoryName, IReadOnlyCollection<CategoryTrendPoint> Points);

public sealed record TrendsReportResponse(
    IReadOnlyCollection<IncomeExpenseTrendItem> IncomeExpenseTrend,
    IReadOnlyCollection<SavingsRateTrendItem> SavingsRateTrend,
    IReadOnlyCollection<CategoryTrendSeries> CategoryTrends
);

public sealed record NetWorthPoint(int Year, int Month, decimal NetWorth);
