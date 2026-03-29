using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Goals;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class GoalsController(AppDbContext context, IAccountAccessService accountAccessService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<GoalResponse>>> GetAll()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var goals = await context.Goals
            .AsNoTracking()
            .Include(x => x.LinkedAccount)
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.TargetDate)
            .ThenBy(x => x.Name)
            .ToListAsync();

        return Ok(goals.Select(MapToResponse).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<GoalResponse>> Create(GoalRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateGoalRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var goal = new Goal
        {
            UserId = userId,
            Name = request.Name.Trim(),
            TargetAmount = request.TargetAmount,
            CurrentAmount = request.CurrentAmount,
            TargetDate = request.TargetDate,
            LinkedAccountId = request.LinkedAccountId,
            Icon = request.Icon,
            Color = request.Color,
            Status = request.CurrentAmount >= request.TargetAmount ? GoalStatus.Completed : request.Status
        };

        context.Goals.Add(goal);
        await context.SaveChangesAsync();
        await context.Entry(goal).Reference(x => x.LinkedAccount).LoadAsync();

        return CreatedAtAction(nameof(GetAll), MapToResponse(goal));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<GoalResponse>> Update(Guid id, GoalRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateGoalRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var goal = await context.Goals.Include(x => x.LinkedAccount)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (goal is null)
        {
            return NotFound();
        }

        goal.Name = request.Name.Trim();
        goal.TargetAmount = request.TargetAmount;
        goal.CurrentAmount = request.CurrentAmount;
        goal.TargetDate = request.TargetDate;
        goal.LinkedAccountId = request.LinkedAccountId;
        goal.Icon = request.Icon;
        goal.Color = request.Color;
        goal.Status = goal.CurrentAmount >= goal.TargetAmount ? GoalStatus.Completed : request.Status;

        await context.SaveChangesAsync();
        await context.Entry(goal).Reference(x => x.LinkedAccount).LoadAsync();

        return Ok(MapToResponse(goal));
    }

    [HttpPost("{id:guid}/contribute")]
    public async Task<ActionResult<GoalResponse>> Contribute(Guid id, GoalContributionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Contribution amount must be greater than 0." });
        }

        var goal = await context.Goals.Include(x => x.LinkedAccount)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (goal is null)
        {
            return NotFound();
        }

        var accountId = request.AccountId ?? goal.LinkedAccountId;
        if (!accountId.HasValue)
        {
            return BadRequest(new { message = "Source account is required for goal contribution." });
        }

        var account = await context.Accounts.FirstOrDefaultAsync(x => x.Id == accountId);
        if (account is null)
        {
            return NotFound(new { message = "Source account not found." });
        }

        if (!await accountAccessService.CanEditAccountAsync(userId, account.Id))
        {
            return Forbid();
        }

        if (account.CurrentBalance < request.Amount)
        {
            return BadRequest(new { message = "Insufficient account balance for contribution." });
        }

        var now = DateTime.UtcNow;
        var transactionDate = request.Date ?? DateOnly.FromDateTime(now);

        account.CurrentBalance -= request.Amount;
        account.LastUpdatedAt = now;
        goal.CurrentAmount += request.Amount;
        goal.Status = goal.CurrentAmount >= goal.TargetAmount ? GoalStatus.Completed : GoalStatus.Active;

        context.Transactions.Add(new FinanceTransaction
        {
            UserId = userId,
            AccountId = account.Id,
            Type = TransactionType.Expense,
            Amount = request.Amount,
            TransactionDate = transactionDate,
            Merchant = $"Goal Contribution: {goal.Name}",
            Note = string.IsNullOrWhiteSpace(request.Note) ? $"Contribution to goal '{goal.Name}'" : request.Note.Trim(),
            PaymentMethod = "Goal",
            Tags = [$"goal:{goal.Id}", "goal", "goal-contribution"],
            CreatedAt = now,
            UpdatedAt = now
        });

        await context.SaveChangesAsync();
        await context.Entry(goal).Reference(x => x.LinkedAccount).LoadAsync();

        return Ok(MapToResponse(goal));
    }

    [HttpPost("{id:guid}/withdraw")]
    public async Task<ActionResult<GoalResponse>> Withdraw(Guid id, GoalContributionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Withdraw amount must be greater than 0." });
        }

        var goal = await context.Goals.Include(x => x.LinkedAccount)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (goal is null)
        {
            return NotFound();
        }

        if (goal.CurrentAmount < request.Amount)
        {
            return BadRequest(new { message = "Withdraw amount exceeds current goal balance." });
        }

        var accountId = request.AccountId ?? goal.LinkedAccountId;
        if (!accountId.HasValue)
        {
            return BadRequest(new { message = "Destination account is required for goal withdrawal." });
        }

        var account = await context.Accounts.FirstOrDefaultAsync(x => x.Id == accountId);
        if (account is null)
        {
            return NotFound(new { message = "Destination account not found." });
        }

        if (!await accountAccessService.CanEditAccountAsync(userId, account.Id))
        {
            return Forbid();
        }

        var now = DateTime.UtcNow;
        var transactionDate = request.Date ?? DateOnly.FromDateTime(now);

        account.CurrentBalance += request.Amount;
        account.LastUpdatedAt = now;
        goal.CurrentAmount -= request.Amount;
        goal.Status = goal.CurrentAmount >= goal.TargetAmount ? GoalStatus.Completed : GoalStatus.Active;

        context.Transactions.Add(new FinanceTransaction
        {
            UserId = userId,
            AccountId = account.Id,
            Type = TransactionType.Income,
            Amount = request.Amount,
            TransactionDate = transactionDate,
            Merchant = $"Goal Withdrawal: {goal.Name}",
            Note = string.IsNullOrWhiteSpace(request.Note) ? $"Withdrawal from goal '{goal.Name}'" : request.Note.Trim(),
            PaymentMethod = "Goal",
            Tags = [$"goal:{goal.Id}", "goal", "goal-withdrawal"],
            CreatedAt = now,
            UpdatedAt = now
        });

        await context.SaveChangesAsync();
        await context.Entry(goal).Reference(x => x.LinkedAccount).LoadAsync();

        return Ok(MapToResponse(goal));
    }

    private async Task<ActionResult?> ValidateGoalRequest(Guid userId, GoalRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Goal name is required." });
        }

        if (request.TargetAmount <= 0)
        {
            return BadRequest(new { message = "Target amount must be greater than 0." });
        }

        if (request.CurrentAmount < 0)
        {
            return BadRequest(new { message = "Current amount cannot be negative." });
        }

        if (request.LinkedAccountId.HasValue)
        {
            var linkedAccountExists = await accountAccessService.CanViewAccountAsync(userId, request.LinkedAccountId.Value);
            if (!linkedAccountExists)
            {
                return NotFound(new { message = "Linked account not found." });
            }
        }

        return null;
    }

    private static GoalResponse MapToResponse(Goal goal)
    {
        var progress = goal.TargetAmount <= 0 ? 0 : decimal.Round((goal.CurrentAmount / goal.TargetAmount) * 100, 2);
        return new GoalResponse(
            goal.Id,
            goal.Name,
            goal.TargetAmount,
            goal.CurrentAmount,
            goal.TargetDate,
            goal.LinkedAccountId,
            goal.LinkedAccount?.Name,
            goal.Icon,
            goal.Color,
            goal.Status,
            progress
        );
    }
}
