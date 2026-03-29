using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Dashboard;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class DashboardController(AppDbContext context, IAccountAccessService accountAccessService) : ApiControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var accessibleAccountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId);

        if (accessibleAccountIds.Count == 0)
        {
            return Ok(new DashboardSummaryResponse(
                0,
                0,
                0,
                [],
                [],
                [],
                [],
                [],
                []));
        }

        var monthlyTransactions = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                (accessibleAccountIds.Contains(x.AccountId) ||
                 (x.DestinationAccountId.HasValue && accessibleAccountIds.Contains(x.DestinationAccountId.Value))) &&
                x.TransactionDate >= monthStart &&
                x.TransactionDate <= monthEnd)
            .ToListAsync();

        var monthIncome = monthlyTransactions
            .Where(x => x.Type == TransactionType.Income)
            .Sum(x => x.Amount);

        var monthExpense = monthlyTransactions
            .Where(x => x.Type == TransactionType.Expense)
            .Sum(x => x.Amount);

        var netBalance = await context.Accounts
            .AsNoTracking()
            .Where(x => accessibleAccountIds.Contains(x.Id))
            .SumAsync(x => x.CurrentBalance);

        var budgetRows = await context.Budgets
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.UserId == userId && x.Month == today.Month && x.Year == today.Year)
            .ToListAsync();

        var budgetCards = budgetRows
            .Select(b =>
            {
                var spent = monthlyTransactions
                    .Where(x => x.Type == TransactionType.Expense && x.CategoryId == b.CategoryId)
                    .Sum(x => x.Amount);
                var usage = b.Amount <= 0 ? 0 : decimal.Round((spent / b.Amount) * 100, 2);
                return new DashboardBudgetCard(b.Id, b.CategoryId, b.Category.Name, b.Amount, spent, usage);
            })
            .OrderByDescending(x => x.UsagePercent)
            .Take(6)
            .ToList();

        var expenseRows = monthlyTransactions
            .Where(x => x.Type == TransactionType.Expense)
            .ToList();

        var categoryIds = expenseRows
            .Where(x => x.CategoryId.HasValue)
            .Select(x => x.CategoryId!.Value)
            .Distinct()
            .ToList();

        var categoryNameMap = await context.Categories
            .AsNoTracking()
            .Where(x => categoryIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        var categorySpend = expenseRows
            .GroupBy(x => x.CategoryId)
            .Select(g =>
            {
                var name = g.Key.HasValue && categoryNameMap.TryGetValue(g.Key.Value, out var value)
                    ? value
                    : "Uncategorized";

                return new DashboardCategorySpend(
                    g.Key,
                    name,
                    g.Sum(x => x.Amount));
            })
            .OrderByDescending(x => x.Amount)
            .Take(6)
            .ToList();

        var trendStartMonth = monthStart.AddMonths(-5);
        var trendRows = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                (accessibleAccountIds.Contains(x.AccountId) ||
                 (x.DestinationAccountId.HasValue && accessibleAccountIds.Contains(x.DestinationAccountId.Value))) &&
                x.Type != TransactionType.Transfer &&
                x.TransactionDate >= trendStartMonth &&
                x.TransactionDate <= monthEnd)
            .ToListAsync();

        var trendMap = trendRows
            .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
            .ToDictionary(
                g => (g.Key.Year, g.Key.Month),
                g =>
                {
                    var income = g.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
                    var expense = g.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);
                    return (income, expense);
                });

        var incomeExpenseTrend = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var month = trendStartMonth.AddMonths(offset);
                var key = (month.Year, month.Month);
                var values = trendMap.GetValueOrDefault(key, (0m, 0m));
                return new DashboardIncomeExpenseTrendPoint(
                    month.Year,
                    month.Month,
                    values.Item1,
                    values.Item2,
                    values.Item1 - values.Item2);
            })
            .ToList();

        var goalRows = await context.Goals
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.TargetDate)
            .ThenBy(x => x.Name)
            .ToListAsync();

        var goalProgress = goalRows
            .Select(x =>
            {
                var progress = x.TargetAmount <= 0
                    ? 0
                    : decimal.Round((x.CurrentAmount / x.TargetAmount) * 100, 2);
                return new DashboardGoalProgress(
                    x.Id,
                    x.Name,
                    x.TargetAmount,
                    x.CurrentAmount,
                    progress,
                    x.Status);
            })
            .OrderByDescending(x => x.ProgressPercent)
            .ThenBy(x => x.GoalName)
            .Take(6)
            .ToList();

        var recentTransactions = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Category)
            .Where(x =>
                accessibleAccountIds.Contains(x.AccountId) ||
                (x.DestinationAccountId.HasValue && accessibleAccountIds.Contains(x.DestinationAccountId.Value)))
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedAt)
            .Take(8)
            .Select(x => new DashboardRecentTransaction(
                x.Id,
                x.TransactionDate,
                string.IsNullOrWhiteSpace(x.Merchant) ? (x.Note ?? "Transaction") : x.Merchant,
                x.Type,
                x.Amount,
                x.Account.Name,
                x.Category != null ? x.Category.Name : null))
            .ToListAsync();

        var upcomingRecurring = await context.RecurringTransactions
            .AsNoTracking()
            .Where(x =>
                (x.UserId == userId || (x.AccountId.HasValue && accessibleAccountIds.Contains(x.AccountId.Value))) &&
                !x.IsPaused &&
                x.NextRunDate >= today &&
                x.NextRunDate <= today.AddDays(14))
            .OrderBy(x => x.NextRunDate)
            .Take(8)
            .Select(x => new DashboardUpcomingRecurring(
                x.Id,
                x.Title,
                x.Amount,
                x.NextRunDate,
                x.Frequency))
            .ToListAsync();

        return Ok(new DashboardSummaryResponse(
            monthIncome,
            monthExpense,
            netBalance,
            budgetCards,
            categorySpend,
            incomeExpenseTrend,
            goalProgress,
            recentTransactions,
            upcomingRecurring));
    }
}
