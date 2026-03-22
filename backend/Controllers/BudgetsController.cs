using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Budgets;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class BudgetsController(AppDbContext context) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<BudgetResponse>>> GetAll([FromQuery] int? month, [FromQuery] int? year)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var query = context.Budgets
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(x => x.UserId == userId);

        if (month.HasValue)
        {
            query = query.Where(x => x.Month == month.Value);
        }

        if (year.HasValue)
        {
            query = query.Where(x => x.Year == year.Value);
        }

        var budgets = await query
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ThenBy(x => x.Category.Name)
            .ToListAsync();

        var responses = new List<BudgetResponse>(budgets.Count);
        foreach (var budget in budgets)
        {
            var spent = await context.Transactions
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    x.CategoryId == budget.CategoryId &&
                    x.Type == TransactionType.Expense &&
                    x.TransactionDate.Month == budget.Month &&
                    x.TransactionDate.Year == budget.Year)
                .SumAsync(x => x.Amount);

            responses.Add(MapToResponse(budget, spent));
        }

        return Ok(responses);
    }

    [HttpPost]
    public async Task<ActionResult<BudgetResponse>> Create(BudgetRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateBudgetRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var exists = await context.Budgets.AnyAsync(x =>
            x.UserId == userId &&
            x.CategoryId == request.CategoryId &&
            x.Month == request.Month &&
            x.Year == request.Year);
        if (exists)
        {
            return Conflict(new { message = "A budget already exists for this category and month." });
        }

        var budget = new Budget
        {
            UserId = userId,
            CategoryId = request.CategoryId,
            Month = request.Month,
            Year = request.Year,
            Amount = request.Amount,
            AlertThresholdPercent = request.AlertThresholdPercent
        };

        context.Budgets.Add(budget);
        await context.SaveChangesAsync();

        await context.Entry(budget).Reference(x => x.Category).LoadAsync();
        return CreatedAtAction(nameof(GetAll), MapToResponse(budget, 0));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BudgetResponse>> Update(Guid id, BudgetRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateBudgetRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var budget = await context.Budgets.Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (budget is null)
        {
            return NotFound();
        }

        var duplicateExists = await context.Budgets.AnyAsync(x =>
            x.Id != id &&
            x.UserId == userId &&
            x.CategoryId == request.CategoryId &&
            x.Month == request.Month &&
            x.Year == request.Year);
        if (duplicateExists)
        {
            return Conflict(new { message = "A budget already exists for this category and month." });
        }

        budget.CategoryId = request.CategoryId;
        budget.Month = request.Month;
        budget.Year = request.Year;
        budget.Amount = request.Amount;
        budget.AlertThresholdPercent = request.AlertThresholdPercent;

        await context.SaveChangesAsync();
        await context.Entry(budget).Reference(x => x.Category).LoadAsync();

        var spent = await context.Transactions
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.CategoryId == budget.CategoryId &&
                x.Type == TransactionType.Expense &&
                x.TransactionDate.Month == budget.Month &&
                x.TransactionDate.Year == budget.Year)
            .SumAsync(x => x.Amount);

        return Ok(MapToResponse(budget, spent));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var budget = await context.Budgets.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (budget is null)
        {
            return NotFound();
        }

        context.Budgets.Remove(budget);
        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("duplicate-last-month")]
    public async Task<ActionResult<DuplicateBudgetResponse>> DuplicateLastMonth([FromQuery] int month, [FromQuery] int year)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (month is < 1 or > 12)
        {
            return BadRequest(new { message = "Month must be between 1 and 12." });
        }

        if (year < 2000)
        {
            return BadRequest(new { message = "Year must be valid." });
        }

        var target = new DateOnly(year, month, 1);
        var source = target.AddMonths(-1);

        var sourceBudgets = await context.Budgets
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.Month == source.Month &&
                x.Year == source.Year)
            .ToListAsync();

        if (sourceBudgets.Count == 0)
        {
            return Ok(new DuplicateBudgetResponse(0, 0, 0));
        }

        var existingCategoryIds = await context.Budgets
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.Month == month &&
                x.Year == year)
            .Select(x => x.CategoryId)
            .ToHashSetAsync();

        var newBudgets = sourceBudgets
            .Where(x => !existingCategoryIds.Contains(x.CategoryId))
            .Select(x => new Budget
            {
                UserId = userId,
                CategoryId = x.CategoryId,
                Month = month,
                Year = year,
                Amount = x.Amount,
                AlertThresholdPercent = x.AlertThresholdPercent
            })
            .ToList();

        if (newBudgets.Count > 0)
        {
            context.Budgets.AddRange(newBudgets);
            await context.SaveChangesAsync();
        }

        return Ok(new DuplicateBudgetResponse(
            sourceBudgets.Count,
            newBudgets.Count,
            sourceBudgets.Count - newBudgets.Count));
    }

    private async Task<ActionResult?> ValidateBudgetRequest(Guid userId, BudgetRequest request)
    {
        if (request.Month is < 1 or > 12)
        {
            return BadRequest(new { message = "Month must be between 1 and 12." });
        }

        if (request.Year < 2000)
        {
            return BadRequest(new { message = "Year must be valid." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Budget amount must be greater than 0." });
        }

        var categoryExists = await context.Categories.AnyAsync(x =>
            x.Id == request.CategoryId &&
            (x.UserId == userId || x.UserId == null) &&
            x.Type == CategoryType.Expense);
        if (!categoryExists)
        {
            return NotFound(new { message = "Expense category not found." });
        }

        return null;
    }

    private static BudgetResponse MapToResponse(Budget budget, decimal spent)
    {
        var usage = budget.Amount <= 0 ? 0 : decimal.Round((spent / budget.Amount) * 100, 2);
        return new BudgetResponse(
            budget.Id,
            budget.CategoryId,
            budget.Category.Name,
            budget.Month,
            budget.Year,
            budget.Amount,
            budget.AlertThresholdPercent,
            spent,
            usage);
    }
}
