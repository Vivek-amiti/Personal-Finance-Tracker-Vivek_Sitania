using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Forecast;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public class ForecastService(AppDbContext context, IAccountAccessService accountAccessService) : IForecastService
{
    public async Task<ForecastMonthResponse> GetMonthForecastAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var accountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountIds.Count == 0)
        {
            return new ForecastMonthResponse(0, 0, 0, 0, 0, false, "No accounts found for forecasting.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthEnd = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));

        var currentBalance = await context.Accounts
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .SumAsync(x => x.CurrentBalance, cancellationToken);

        var simulation = await BuildDailySimulationAsync(userId, accountIds, today, monthEnd, currentBalance, cancellationToken);
        var projectedEnd = simulation.Points.Count == 0 ? currentBalance : simulation.Points.Last().ProjectedBalance;
        var minProjected = simulation.Points.Count == 0 ? currentBalance : simulation.Points.Min(x => x.ProjectedBalance);
        var negativeBalanceLikely = minProjected < 0;
        var safeToSpend = negativeBalanceLikely ? 0 : decimal.Max(0, projectedEnd);

        string? warning = null;
        if (negativeBalanceLikely)
        {
            warning = "Negative balance is likely before month end.";
        }
        else if (simulation.UsedSparseFallback)
        {
            warning = "Forecast uses limited history and may be less accurate.";
        }

        return new ForecastMonthResponse(
            decimal.Round(currentBalance, 2),
            decimal.Round(projectedEnd, 2),
            decimal.Round(safeToSpend, 2),
            decimal.Round(simulation.ExpectedRecurringIncome, 2),
            decimal.Round(simulation.ExpectedRecurringExpense, 2),
            negativeBalanceLikely,
            warning);
    }

    public async Task<IReadOnlyCollection<ForecastDailyPoint>> GetDailyForecastAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var accountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountIds.Count == 0)
        {
            return [];
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthEnd = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        var currentBalance = await context.Accounts
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .SumAsync(x => x.CurrentBalance, cancellationToken);

        var simulation = await BuildDailySimulationAsync(userId, accountIds, today, monthEnd, currentBalance, cancellationToken);
        return simulation.Points;
    }

    private async Task<DailySimulationResult> BuildDailySimulationAsync(
        Guid userId,
        IReadOnlyCollection<Guid> accountIds,
        DateOnly today,
        DateOnly monthEnd,
        decimal currentBalance,
        CancellationToken cancellationToken)
    {
        var historyStart = today.AddMonths(-6);
        var historyEnd = today.AddDays(-1);

        var historyRows = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                (accountIds.Contains(x.AccountId) || (x.DestinationAccountId.HasValue && accountIds.Contains(x.DestinationAccountId.Value))) &&
                x.Type != TransactionType.Transfer &&
                x.TransactionDate >= historyStart &&
                x.TransactionDate <= historyEnd)
            .ToListAsync(cancellationToken);

        var historyByDay = historyRows
            .GroupBy(x => x.TransactionDate)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(x => x.Type == TransactionType.Income ? x.Amount : -x.Amount));

        var usedSparseFallback = historyByDay.Count < 10;
        decimal averageDailyNet;
        if (historyByDay.Count == 0)
        {
            averageDailyNet = 0;
        }
        else if (usedSparseFallback)
        {
            var dayCount = Math.Max(1, (today.ToDateTime(TimeOnly.MinValue) - historyStart.ToDateTime(TimeOnly.MinValue)).Days);
            averageDailyNet = historyByDay.Values.Sum() / dayCount;
        }
        else
        {
            averageDailyNet = historyByDay.Values.Sum() / historyByDay.Count;
        }

        var recurringRows = await context.RecurringTransactions
            .AsNoTracking()
            .Where(x =>
                x.AutoCreateTransaction &&
                !x.IsPaused &&
                x.Type != TransactionType.Transfer &&
                (x.AccountId == null || accountIds.Contains(x.AccountId.Value)) &&
                (x.UserId == userId || (x.AccountId.HasValue && accountIds.Contains(x.AccountId.Value))) &&
                x.NextRunDate <= monthEnd)
            .ToListAsync(cancellationToken);

        var recurringNetByDate = new Dictionary<DateOnly, decimal>();
        decimal expectedRecurringIncome = 0;
        decimal expectedRecurringExpense = 0;

        foreach (var recurring in recurringRows)
        {
            var runDate = recurring.NextRunDate;
            while (runDate <= monthEnd)
            {
                if (runDate >= today && (!recurring.EndDate.HasValue || runDate <= recurring.EndDate.Value))
                {
                    var signedAmount = recurring.Type == TransactionType.Income ? recurring.Amount : -recurring.Amount;
                    recurringNetByDate[runDate] = recurringNetByDate.GetValueOrDefault(runDate) + signedAmount;

                    if (signedAmount >= 0)
                    {
                        expectedRecurringIncome += signedAmount;
                    }
                    else
                    {
                        expectedRecurringExpense += -signedAmount;
                    }
                }

                runDate = IncrementDate(runDate, recurring.Frequency);
                if (recurring.EndDate.HasValue && runDate > recurring.EndDate.Value)
                {
                    break;
                }
            }
        }

        var points = new List<ForecastDailyPoint>();
        var runningBalance = currentBalance;
        points.Add(new ForecastDailyPoint(today, decimal.Round(runningBalance, 2)));

        var cursor = today.AddDays(1);
        while (cursor <= monthEnd)
        {
            runningBalance += averageDailyNet;
            runningBalance += recurringNetByDate.GetValueOrDefault(cursor);
            points.Add(new ForecastDailyPoint(cursor, decimal.Round(runningBalance, 2)));
            cursor = cursor.AddDays(1);
        }

        return new DailySimulationResult(
            points,
            usedSparseFallback,
            expectedRecurringIncome,
            expectedRecurringExpense);
    }

    private static DateOnly IncrementDate(DateOnly date, RecurringFrequency frequency)
    {
        return frequency switch
        {
            RecurringFrequency.Daily => date.AddDays(1),
            RecurringFrequency.Weekly => date.AddDays(7),
            RecurringFrequency.Monthly => date.AddMonths(1),
            RecurringFrequency.Yearly => date.AddYears(1),
            _ => date.AddMonths(1)
        };
    }

    private sealed record DailySimulationResult(
        IReadOnlyCollection<ForecastDailyPoint> Points,
        bool UsedSparseFallback,
        decimal ExpectedRecurringIncome,
        decimal ExpectedRecurringExpense
    );
}
