using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Reports;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class ReportsController(AppDbContext context) : ApiControllerBase
{
    [HttpGet("category-spend")]
    public async Task<ActionResult<IReadOnlyCollection<CategorySpendItem>>> GetCategorySpend(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? categoryId,
        [FromQuery] TransactionType? type)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var start = fromDate ?? DateOnly.FromDateTime(new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1));
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var query = context.Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.TransactionDate >= start &&
                x.TransactionDate <= end);

        query = type.HasValue
            ? query.Where(x => x.Type == type.Value)
            : query.Where(x => x.Type == TransactionType.Expense);

        if (accountId.HasValue)
        {
            query = query.Where(x => x.AccountId == accountId.Value);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        var rows = await query
            .Include(x => x.Category)
            .ToListAsync();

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
        [FromQuery] TransactionType? type)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var start = fromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-5));
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var rows = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.TransactionDate >= start &&
                x.TransactionDate <= end)
            .Where(x => type.HasValue ? x.Type == type.Value : x.Type != TransactionType.Transfer)
            .ToListAsync();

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
    public async Task<ActionResult<IReadOnlyCollection<SavingsProgressItem>>> GetSavingsProgress()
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
            .ToListAsync();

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
    public async Task<ActionResult<IReadOnlyCollection<AccountBalanceTrendItem>>> GetAccountBalanceTrend()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var items = await context.Accounts
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Name)
            .Select(x => new AccountBalanceTrendItem(x.Id, x.Name, x.CurrentBalance, today))
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("export-csv")]
    public async Task<ActionResult> ExportCsv(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] TransactionType? type,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? categoryId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var start = fromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1));
        var end = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var query = context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Category)
            .Where(x =>
                x.UserId == userId &&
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
            .ToListAsync();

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

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
