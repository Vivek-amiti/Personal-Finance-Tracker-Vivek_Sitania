namespace PersonalFinanceTracker.Api.DTOs.Forecast;

public sealed record ForecastMonthResponse(
    decimal CurrentBalance,
    decimal ForecastedEndOfMonthBalance,
    decimal SafeToSpend,
    decimal ExpectedRecurringIncome,
    decimal ExpectedRecurringExpense,
    bool NegativeBalanceLikely,
    string? Warning
);

public sealed record ForecastDailyPoint(
    DateOnly Date,
    decimal ProjectedBalance
);
