using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Reports;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class ReportsController(AppDbContext context, IAccountAccessService accountAccessService) : ApiControllerBase
{
    [HttpGet("category-spend")]
    public async Task<ActionResult<IReadOnlyCollection<CategorySpendItem>>> GetCategorySpend(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? categoryId,
        [FromQuery] TransactionType? type,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accountSet = await GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountSet.Count == 0)
        {
            return Ok(Array.Empty<CategorySpendItem>());
        }

        if (accountId.HasValue && !accountSet.Contains(accountId.Value))
        {
            return Forbid();
        }

        var start = fromDate ?? DateOnly.FromDateTime(new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1));
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var query = BuildAccessibleTransactionQuery(accountSet)
            .Where(x => x.TransactionDate >= start && x.TransactionDate <= end);

        query = type.HasValue
            ? query.Where(x => x.Type == type.Value)
            : query.Where(x => x.Type == TransactionType.Expense);

        if (accountId.HasValue)
        {
            query = query.Where(x => x.AccountId == accountId.Value || x.DestinationAccountId == accountId.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        var rows = await query
            .Include(x => x.Category)
            .ToListAsync(cancellationToken);

        var items = rows
            .GroupBy(x => new
            {
                x.CategoryId,
                CategoryName = x.Category?.Name ?? "Uncategorized"
            })
            .Select(g => new CategorySpendItem(g.Key.CategoryId, g.Key.CategoryName, g.Sum(x => x.Amount)))
            .OrderByDescending(x => x.TotalAmount)
            .ToList();

        return Ok(items);
    }

    [HttpGet("income-vs-expense")]
    public async Task<ActionResult<IReadOnlyCollection<IncomeExpenseTrendItem>>> GetIncomeVsExpense(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] TransactionType? type,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accountSet = await GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountSet.Count == 0)
        {
            return Ok(Array.Empty<IncomeExpenseTrendItem>());
        }

        var start = fromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-5));
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var rows = await BuildAccessibleTransactionQuery(accountSet)
            .Where(x =>
                x.TransactionDate >= start &&
                x.TransactionDate <= end)
            .Where(x => type.HasValue ? x.Type == type.Value : x.Type != TransactionType.Transfer)
            .ToListAsync(cancellationToken);

        var items = rows
            .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
            .Select(g =>
            {
                var income = g.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount);
                var expense = g.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount);
                return new IncomeExpenseTrendItem(
                    g.Key.Year,
                    g.Key.Month,
                    income,
                    expense,
                    income - expense);
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToList();

        return Ok(items);
    }

    [HttpGet("savings-progress")]
    public async Task<ActionResult<IReadOnlyCollection<SavingsProgressItem>>> GetSavingsProgress(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var rows = await context.Goals
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.TargetDate)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(x =>
            {
                var progress = x.TargetAmount <= 0
                    ? 0
                    : decimal.Round((x.CurrentAmount / x.TargetAmount) * 100, 2);
                return new SavingsProgressItem(
                    x.Id,
                    x.Name,
                    x.TargetAmount,
                    x.CurrentAmount,
                    progress,
                    x.Status,
                    x.TargetDate);
            })
            .ToList();

        return Ok(items);
    }

    [HttpGet("account-balance-trend")]
    public async Task<ActionResult<IReadOnlyCollection<AccountBalanceTrendItem>>> GetAccountBalanceTrend(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accountSet = await GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountSet.Count == 0)
        {
            return Ok(Array.Empty<AccountBalanceTrendItem>());
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var items = await context.Accounts
            .AsNoTracking()
            .Where(x => accountSet.Contains(x.Id))
            .OrderBy(x => x.Name)
            .Select(x => new AccountBalanceTrendItem(x.Id, x.Name, x.CurrentBalance, today))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("trends")]
    public async Task<ActionResult<TrendsReportResponse>> GetTrends(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? categoryId,
        [FromQuery] TransactionType? type,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accountSet = await GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountSet.Count == 0)
        {
            return Ok(new TrendsReportResponse([], [], []));
        }

        if (accountId.HasValue && !accountSet.Contains(accountId.Value))
        {
            return Forbid();
        }

        var start = fromDate ?? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(-11);
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var query = BuildAccessibleTransactionQuery(accountSet)
            .Where(x => x.TransactionDate >= start && x.TransactionDate <= end)
            .Include(x => x.Category)
            .AsQueryable();

        if (accountId.HasValue)
        {
            query = query.Where(x => x.AccountId == accountId.Value || x.DestinationAccountId == accountId.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(x => x.Type == type.Value);
        }
        else
        {
            query = query.Where(x => x.Type != TransactionType.Transfer);
        }

        var rows = await query.ToListAsync(cancellationToken);
        var months = BuildMonthRange(start, end);

        var monthMap = rows
            .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
            .ToDictionary(g => (g.Key.Year, g.Key.Month), g => new
            {
                Income = g.Where(x => x.Type == TransactionType.Income).Sum(x => x.Amount),
                Expense = g.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Amount)
            });

        var incomeExpenseTrend = months
            .Select(month =>
            {
                var values = monthMap.GetValueOrDefault((month.Year, month.Month), new { Income = 0m, Expense = 0m });
                return new IncomeExpenseTrendItem(month.Year, month.Month, values.Income, values.Expense, values.Income - values.Expense);
            })
            .ToList();

        var savingsTrend = incomeExpenseTrend
            .Select(x =>
            {
                var rate = x.Income <= 0 ? 0 : decimal.Round(((x.Income - x.Expense) / x.Income) * 100, 2);
                return new SavingsRateTrendItem(x.Year, x.Month, rate);
            })
            .ToList();

        var topCategoryNames = rows
            .Where(x => x.Type == TransactionType.Expense)
            .GroupBy(x => x.Category?.Name ?? "Uncategorized")
            .Select(g => new { Name = g.Key, Amount = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Amount)
            .Take(5)
            .Select(x => x.Name)
            .ToList();

        var categoryTrends = new List<CategoryTrendSeries>();
        foreach (var categoryName in topCategoryNames)
        {
            var monthSpend = rows
                .Where(x => x.Type == TransactionType.Expense && (x.Category?.Name ?? "Uncategorized") == categoryName)
                .GroupBy(x => new { x.TransactionDate.Year, x.TransactionDate.Month })
                .ToDictionary(g => (g.Key.Year, g.Key.Month), g => g.Sum(x => x.Amount));

            var points = months
                .Select(month => new CategoryTrendPoint(
                    month.Year,
                    month.Month,
                    monthSpend.GetValueOrDefault((month.Year, month.Month), 0)))
                .ToList();

            categoryTrends.Add(new CategoryTrendSeries(categoryName, points));
        }

        return Ok(new TrendsReportResponse(incomeExpenseTrend, savingsTrend, categoryTrends));
    }

    [HttpGet("net-worth")]
    public async Task<ActionResult<IReadOnlyCollection<NetWorthPoint>>> GetNetWorth(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accountSet = await GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountSet.Count == 0)
        {
            return Ok(Array.Empty<NetWorthPoint>());
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = fromDate ?? new DateOnly(today.Year, today.Month, 1).AddMonths(-11);
        var end = toDate ?? today;
        var monthRange = BuildMonthRange(start, end);

        var currentBalance = await context.Accounts
            .AsNoTracking()
            .Where(x => accountSet.Contains(x.Id))
            .SumAsync(x => x.CurrentBalance, cancellationToken);

        var allRows = await BuildAccessibleTransactionQuery(accountSet)
            .Where(x => x.TransactionDate >= start && x.TransactionDate <= today)
            .ToListAsync(cancellationToken);

        var accountLookup = accountSet.ToHashSet();
        var points = new List<NetWorthPoint>(monthRange.Count);
        foreach (var month in monthRange)
        {
            var monthEnd = new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
            var futureDelta = allRows
                .Where(x => x.TransactionDate > monthEnd)
                .Sum(x => CalculateNetEffect(x, accountLookup));

            points.Add(new NetWorthPoint(month.Year, month.Month, decimal.Round(currentBalance - futureDelta, 2)));
        }

        return Ok(points);
    }

    [HttpGet("export-csv")]
    public async Task<ActionResult> ExportCsv(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] TransactionType? type,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? categoryId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accountSet = await GetAccessibleAccountIdsAsync(userId, cancellationToken);
        if (accountSet.Count == 0)
        {
            return File(Array.Empty<byte>(), "text/csv", "transactions_empty.csv");
        }

        if (accountId.HasValue && !accountSet.Contains(accountId.Value))
        {
            return Forbid();
        }

        var start = fromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1));
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var query = BuildAccessibleTransactionQuery(accountSet)
            .Include(x => x.Account)
            .Include(x => x.Category)
            .Where(x =>
                x.TransactionDate >= start &&
                x.TransactionDate <= end);

        if (type.HasValue)
        {
            query = query.Where(x => x.Type == type.Value);
        }

        if (accountId.HasValue)
        {
            query = query.Where(x => x.AccountId == accountId.Value || x.DestinationAccountId == accountId.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        var rows = await query
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Date,Type,Amount,Account,Category,Merchant,Note");

        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(row.TransactionDate.ToString("yyyy-MM-dd")),
                EscapeCsv(row.Type.ToString()),
                EscapeCsv(row.Amount.ToString("0.00")),
                EscapeCsv(row.Account.Name),
                EscapeCsv(row.Category?.Name ?? string.Empty),
                EscapeCsv(row.Merchant ?? string.Empty),
                EscapeCsv(row.Note ?? string.Empty)));
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var filename = $"transactions_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
        return File(bytes, "text/csv", filename);
    }

    private IQueryable<FinanceTransaction> BuildAccessibleTransactionQuery(IReadOnlyCollection<Guid> accountSet)
    {
        return context.Transactions
            .AsNoTracking()
            .Where(x =>
                accountSet.Contains(x.AccountId) ||
                (x.DestinationAccountId.HasValue && accountSet.Contains(x.DestinationAccountId.Value)));
    }

    private async Task<List<Guid>> GetAccessibleAccountIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var accountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId, cancellationToken);
        return accountIds.ToList();
    }

    private static List<DateOnly> BuildMonthRange(DateOnly start, DateOnly end)
    {
        var startMonth = new DateOnly(start.Year, start.Month, 1);
        var endMonth = new DateOnly(end.Year, end.Month, 1);
        var result = new List<DateOnly>();

        var cursor = startMonth;
        while (cursor <= endMonth)
        {
            result.Add(cursor);
            cursor = cursor.AddMonths(1);
        }

        return result;
    }

    private static decimal CalculateNetEffect(FinanceTransaction transaction, IReadOnlySet<Guid> accountSet)
    {
        var effect = 0m;

        if (accountSet.Contains(transaction.AccountId))
        {
            effect += transaction.Type switch
            {
                TransactionType.Income => transaction.Amount,
                TransactionType.Expense => -transaction.Amount,
                TransactionType.Transfer => -transaction.Amount,
                _ => 0
            };
        }

        if (transaction.Type == TransactionType.Transfer &&
            transaction.DestinationAccountId.HasValue &&
            accountSet.Contains(transaction.DestinationAccountId.Value))
        {
            effect += transaction.Amount;
        }

        return effect;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
