using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Recurring;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class RecurringController(AppDbContext context, IAccountAccessService accountAccessService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<RecurringTransactionResponse>>> GetAll()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accessibleAccountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId);

        var recurring = await context.RecurringTransactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Category)
            .Where(x => x.UserId == userId || (x.AccountId.HasValue && accessibleAccountIds.Contains(x.AccountId.Value)))
            .OrderBy(x => x.NextRunDate)
            .ThenBy(x => x.Title)
            .ToListAsync();

        return Ok(recurring.Select(MapToResponse).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<RecurringTransactionResponse>> Create(RecurringTransactionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var recurring = new RecurringTransaction
        {
            UserId = userId,
            Title = request.Title.Trim(),
            Type = request.Type,
            Amount = request.Amount,
            CategoryId = request.CategoryId,
            AccountId = request.AccountId,
            Frequency = request.Frequency,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            NextRunDate = request.NextRunDate ?? request.StartDate,
            AutoCreateTransaction = request.AutoCreateTransaction,
            IsPaused = request.IsPaused
        };

        context.RecurringTransactions.Add(recurring);
        await context.SaveChangesAsync();

        await context.Entry(recurring).Reference(x => x.Account).LoadAsync();
        await context.Entry(recurring).Reference(x => x.Category).LoadAsync();

        return CreatedAtAction(nameof(GetAll), MapToResponse(recurring));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RecurringTransactionResponse>> Update(Guid id, RecurringTransactionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var recurring = await context.RecurringTransactions
            .Include(x => x.Account)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (recurring is null)
        {
            return NotFound();
        }

        if (!await CanManageRecurringAsync(userId, recurring))
        {
            return Forbid();
        }

        recurring.Title = request.Title.Trim();
        recurring.Type = request.Type;
        recurring.Amount = request.Amount;
        recurring.CategoryId = request.CategoryId;
        recurring.AccountId = request.AccountId;
        recurring.Frequency = request.Frequency;
        recurring.StartDate = request.StartDate;
        recurring.EndDate = request.EndDate;
        recurring.NextRunDate = request.NextRunDate ?? request.StartDate;
        recurring.AutoCreateTransaction = request.AutoCreateTransaction;
        recurring.IsPaused = request.IsPaused;

        await context.SaveChangesAsync();
        await context.Entry(recurring).Reference(x => x.Account).LoadAsync();
        await context.Entry(recurring).Reference(x => x.Category).LoadAsync();

        return Ok(MapToResponse(recurring));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var recurring = await context.RecurringTransactions.FirstOrDefaultAsync(x => x.Id == id);
        if (recurring is null)
        {
            return NotFound();
        }

        if (!await CanManageRecurringAsync(userId, recurring))
        {
            return Forbid();
        }

        context.RecurringTransactions.Remove(recurring);
        await context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id:guid}/pause")]
    public async Task<ActionResult<RecurringTransactionResponse>> SetPaused(Guid id, RecurringPauseRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var recurring = await context.RecurringTransactions
            .Include(x => x.Account)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (recurring is null)
        {
            return NotFound();
        }

        if (!await CanManageRecurringAsync(userId, recurring))
        {
            return Forbid();
        }

        recurring.IsPaused = request.IsPaused;
        await context.SaveChangesAsync();

        return Ok(MapToResponse(recurring));
    }

    private async Task<ActionResult?> ValidateRequest(Guid userId, RecurringTransactionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new { message = "Title is required." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Amount must be greater than 0." });
        }

        if (request.EndDate.HasValue && request.EndDate.Value < request.StartDate)
        {
            return BadRequest(new { message = "End date cannot be before start date." });
        }

        if (request.AccountId.HasValue)
        {
            var canEdit = await accountAccessService.CanEditAccountAsync(userId, request.AccountId.Value);
            if (!canEdit)
            {
                return NotFound(new { message = "Account not found." });
            }
        }

        if (request.CategoryId.HasValue)
        {
            var categoryExists = await context.Categories.AnyAsync(x =>
                x.Id == request.CategoryId.Value &&
                (x.UserId == userId || x.UserId == null));
            if (!categoryExists)
            {
                return NotFound(new { message = "Category not found." });
            }
        }

        return null;
    }

    private async Task<bool> CanManageRecurringAsync(Guid userId, RecurringTransaction recurring)
    {
        if (recurring.UserId == userId)
        {
            return true;
        }

        return recurring.AccountId.HasValue &&
               await accountAccessService.CanEditAccountAsync(userId, recurring.AccountId.Value);
    }

    private static RecurringTransactionResponse MapToResponse(RecurringTransaction item)
    {
        return new RecurringTransactionResponse(
            item.Id,
            item.Title,
            item.Type,
            item.Amount,
            item.CategoryId,
            item.Category?.Name,
            item.AccountId,
            item.Account?.Name,
            item.Frequency,
            item.StartDate,
            item.EndDate,
            item.NextRunDate,
            item.AutoCreateTransaction,
            item.IsPaused
        );
    }
}
