using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Dashboard;

public sealed record DashboardSummaryResponse(
    decimal CurrentMonthIncome,
    decimal CurrentMonthExpense,
    decimal NetBalance,
    IReadOnlyCollection<DashboardBudgetCard> BudgetCards,
    IReadOnlyCollection<DashboardCategorySpend> CategorySpend,
    IReadOnlyCollection<DashboardIncomeExpenseTrendPoint> IncomeExpenseTrend,
    IReadOnlyCollection<DashboardGoalProgress> GoalProgress,
    IReadOnlyCollection<DashboardRecentTransaction> RecentTransactions,
    IReadOnlyCollection<DashboardUpcomingRecurring> UpcomingRecurring
);

public sealed record DashboardBudgetCard(
    Guid BudgetId,
    Guid CategoryId,
    string CategoryName,
    decimal BudgetAmount,
    decimal SpentAmount,
    decimal UsagePercent
);

public sealed record DashboardCategorySpend(
    Guid? CategoryId,
    string CategoryName,
    decimal Amount
);

public sealed record DashboardIncomeExpenseTrendPoint(
    int Year,
    int Month,
    decimal Income,
    decimal Expense,
    decimal Net
);

public sealed record DashboardGoalProgress(
    Guid GoalId,
    string GoalName,
    decimal TargetAmount,
    decimal CurrentAmount,
    decimal ProgressPercent,
    GoalStatus Status
);

public sealed record DashboardRecentTransaction(
    Guid Id,
    DateOnly Date,
    string MerchantOrNote,
    TransactionType Type,
    decimal Amount,
    string AccountName,
    string? CategoryName
);

public sealed record DashboardUpcomingRecurring(
    Guid Id,
    string Title,
    decimal Amount,
    DateOnly NextRunDate,
    RecurringFrequency Frequency
);
