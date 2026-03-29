using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Insights;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public class InsightsService(AppDbContext context, IAccountAccessService accountAccessService) : IInsightsService
{
    public async Task<HealthScoreResponse> GetHealthScoreAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var accountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountIds.Count == 0)
        {
            return new HealthScoreResponse(
                0,
                new HealthScoreBreakdown(0, 0, 0, 0),
                ["Create an account and add transactions to calculate your health score."]);
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var sixMonthStart = monthStart.AddMonths(-5);

        var transactionRows = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                (accountIds.Contains(x.AccountId) || (x.DestinationAccountId.HasValue && accountIds.Contains(x.DestinationAccountId.Value))) &&
                x.TransactionDate >= sixMonthStart &&
                x.TransactionDate <= monthEnd)
            .ToListAsync(cancellationToken);

        var currentMonthRows = transactionRows
            .Where(x => x.TransactionDate >= monthStart && x.TransactionDate <= monthEnd)
            .ToList();

        var incomeCurrent = currentMonthRows.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
        var expenseCurrent = currentMonthRows.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);

        var savingsRateScore = CalculateSavingsRateScore(incomeCurrent, expenseCurrent);
        var expenseStabilityScore = CalculateExpenseStabilityScore(transactionRows, sixMonthStart);
        var budgetAdherenceScore = await CalculateBudgetAdherenceScoreAsync(userId, accountIds, monthStart, monthEnd, cancellationToken);
        var cashBufferScore = await CalculateCashBufferScoreAsync(accountIds, transactionRows, today, cancellationToken);

        var score = decimal.Round(
            savingsRateScore * 0.35m +
            expenseStabilityScore * 0.2m +
            budgetAdherenceScore * 0.25m +
            cashBufferScore * 0.2m, 2);

        var suggestions = BuildSuggestions(savingsRateScore, expenseStabilityScore, budgetAdherenceScore, cashBufferScore);

        return new HealthScoreResponse(
            score,
            new HealthScoreBreakdown(
                decimal.Round(savingsRateScore, 2),
                decimal.Round(expenseStabilityScore, 2),
                decimal.Round(budgetAdherenceScore, 2),
                decimal.Round(cashBufferScore, 2)),
            suggestions);
    }

    public async Task<IReadOnlyCollection<InsightItem>> GetInsightsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var accountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountIds.Count == 0)
        {
            return [];
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currentStart = new DateOnly(today.Year, today.Month, 1);
        var previousStart = currentStart.AddMonths(-1);
        var previousEnd = currentStart.AddDays(-1);

        var rows = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x =>
                (accountIds.Contains(x.AccountId) || (x.DestinationAccountId.HasValue && accountIds.Contains(x.DestinationAccountId.Value))) &&
                x.TransactionDate >= previousStart &&
                x.TransactionDate <= today)
            .ToListAsync(cancellationToken);

        var currentRows = rows.Where(x => x.TransactionDate >= currentStart).ToList();
        var previousRows = rows.Where(x => x.TransactionDate >= previousStart && x.TransactionDate <= previousEnd).ToList();

        var currentExpense = currentRows.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);
        var previousExpense = previousRows.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);
        var currentIncome = currentRows.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
        var previousIncome = previousRows.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);

        var items = new List<InsightItem>();

        if (previousExpense > 0)
        {
            var expenseDiffPct = decimal.Round(((currentExpense - previousExpense) / previousExpense) * 100, 1);
            var severity = expenseDiffPct > 15 ? "warning" : "info";
            var title = expenseDiffPct >= 0 ? "Spending Increased" : "Spending Reduced";
            items.Add(new InsightItem(
                "Spending",
                title,
                $"Overall spending changed by {expenseDiffPct}% compared to last month.",
                severity));
        }

        var currentSavings = currentIncome - currentExpense;
        var previousSavings = previousIncome - previousExpense;
        if (currentSavings > previousSavings)
        {
            items.Add(new InsightItem(
                "Savings",
                "Savings Improved",
                "You saved more this month than last month.",
                "success"));
        }
        else if (currentSavings < previousSavings)
        {
            items.Add(new InsightItem(
                "Savings",
                "Savings Dropped",
                "Your net savings are below last month.",
                "warning"));
        }

        var foodCurrent = currentRows
            .Where(x => x.Type == TransactionType.Expense && x.Category != null && x.Category.Name.ToLower() == "food")
            .Sum(x => x.Amount);
        var foodPrevious = previousRows
            .Where(x => x.Type == TransactionType.Expense && x.Category != null && x.Category.Name.ToLower() == "food")
            .Sum(x => x.Amount);

        if (foodPrevious > 0)
        {
            var foodDiffPct = decimal.Round(((foodCurrent - foodPrevious) / foodPrevious) * 100, 1);
            var foodTitle = foodDiffPct >= 0 ? "Food Spend Increased" : "Food Spend Reduced";
            var severity = foodDiffPct > 20 ? "warning" : "info";
            items.Add(new InsightItem(
                "Category",
                foodTitle,
                $"Food spending changed by {foodDiffPct}% month over month.",
                severity));
        }

        var topCategory = currentRows
            .Where(x => x.Type == TransactionType.Expense)
            .GroupBy(x => x.Category?.Name ?? "Uncategorized")
            .Select(g => new { Category = g.Key, Amount = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Amount)
            .FirstOrDefault();

        if (topCategory is not null && topCategory.Amount > 0)
        {
            items.Add(new InsightItem(
                "Category",
                "Top Expense Category",
                $"{topCategory.Category} is your highest spend category this month.",
                "info"));
        }

        var health = await GetHealthScoreAsync(userId, cancellationToken);
        if (health.Score < 50)
        {
            items.Add(new InsightItem(
                "Health",
                "Financial Health Needs Attention",
                "Your health score is below 50. Review budgets and recurring expenses.",
                "warning"));
        }

        return items.Take(8).ToList();
    }

    private static decimal CalculateSavingsRateScore(decimal income, decimal expense)
    {
        if (income <= 0)
        {
            return 25;
        }

        var rate = (income - expense) / income;
        if (rate <= 0)
        {
            return 20;
        }

        if (rate < 0.1m)
        {
            return 40;
        }

        if (rate < 0.2m)
        {
            return 60;
        }

        if (rate < 0.3m)
        {
            return 80;
        }

        return 100;
    }

    private static decimal CalculateExpenseStabilityScore(IReadOnlyCollection<FinanceTransaction> rows, DateOnly sixMonthStart)
    {
        var monthlyExpenseSeries = rows
            .Where(x => x.Type == TransactionType.Expense && x.TransactionDate >= sixMonthStart)
            .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
            .Select(g => g.Sum(x => x.Amount))
            .ToList();

        if (monthlyExpenseSeries.Count < 3)
        {
            return 60;
        }

        var avg = monthlyExpenseSeries.Average(x => (double)x);
        if (avg <= 0)
        {
            return 80;
        }

        var variance = monthlyExpenseSeries
            .Select(x => Math.Pow((double)x - avg, 2))
            .Average();

        var stdDev = Math.Sqrt(variance);
        var coefficient = stdDev / avg;
        var score = 100m - (decimal)(coefficient * 120d);

        return decimal.Clamp(score, 0, 100);
    }

    private async Task<decimal> CalculateBudgetAdherenceScoreAsync(
        Guid userId,
        IReadOnlyCollection<Guid> accountIds,
        DateOnly monthStart,
        DateOnly monthEnd,
        CancellationToken cancellationToken)
    {
        var budgets = await context.Budgets
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.Month == monthStart.Month && x.Year == monthStart.Year)
            .ToListAsync(cancellationToken);

        if (budgets.Count == 0)
        {
            return 60;
        }

        var expensesByCategory = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                (accountIds.Contains(x.AccountId) || (x.DestinationAccountId.HasValue && accountIds.Contains(x.DestinationAccountId.Value))) &&
                x.Type == TransactionType.Expense &&
                x.TransactionDate >= monthStart &&
                x.TransactionDate <= monthEnd &&
                x.CategoryId.HasValue)
            .GroupBy(x => x.CategoryId!.Value)
            .Select(g => new { CategoryId = g.Key, Amount = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Amount, cancellationToken);

        var scores = new List<decimal>();
        foreach (var budget in budgets)
        {
            var spent = expensesByCategory.GetValueOrDefault(budget.CategoryId);
            if (budget.Amount <= 0)
            {
                continue;
            }

            var ratio = spent / budget.Amount;
            var score = ratio switch
            {
                <= 1m => 100m,
                <= 1.2m => 70m,
                <= 1.5m => 40m,
                _ => 10m
            };

            scores.Add(score);
        }

        return scores.Count == 0 ? 60 : scores.Average();
    }

    private async Task<decimal> CalculateCashBufferScoreAsync(
        IReadOnlyCollection<Guid> accountIds,
        IReadOnlyCollection<FinanceTransaction> transactionRows,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var currentBalance = await context.Accounts
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .SumAsync(x => x.CurrentBalance, cancellationToken);

        var threeMonthStart = new DateOnly(today.Year, today.Month, 1).AddMonths(-2);
        var expenseByMonth = transactionRows
            .Where(x => x.Type == TransactionType.Expense && x.TransactionDate >= threeMonthStart)
            .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
            .Select(g => g.Sum(x => x.Amount))
            .ToList();

        var avgMonthlyExpense = expenseByMonth.Count == 0 ? 0 : expenseByMonth.Average();
        if (avgMonthlyExpense <= 0)
        {
            return 80;
        }

        var coverageMonths = currentBalance / avgMonthlyExpense;
        return coverageMonths switch
        {
            < 0 => 0,
            < 0.5m => 20,
            < 1m => 40,
            < 2m => 60,
            < 3m => 75,
            < 6m => 90,
            _ => 100
        };
    }

    private static IReadOnlyCollection<string> BuildSuggestions(
        decimal savingsRateScore,
        decimal expenseStabilityScore,
        decimal budgetAdherenceScore,
        decimal cashBufferScore)
    {
        var suggestions = new List<string>();

        if (savingsRateScore < 60)
        {
            suggestions.Add("Increase monthly savings rate by reducing discretionary expenses.");
        }

        if (expenseStabilityScore < 60)
        {
            suggestions.Add("Your monthly spending is volatile. Review recurring and variable categories.");
        }

        if (budgetAdherenceScore < 60)
        {
            suggestions.Add("Budget overruns detected. Tighten limits for high-spend categories.");
        }

        if (cashBufferScore < 60)
        {
            suggestions.Add("Build emergency cash reserves to cover at least 2 months of expenses.");
        }

        if (suggestions.Count == 0)
        {
            suggestions.Add("Financial health looks strong. Keep monitoring trends and optimize savings goals.");
        }

        return suggestions;
    }
}
