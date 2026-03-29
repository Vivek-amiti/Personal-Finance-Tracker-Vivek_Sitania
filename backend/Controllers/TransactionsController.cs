using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Transactions;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class TransactionsController(
    AppDbContext context,
    IAccountAccessService accountAccessService,
    IRulesEngineService rulesEngineService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult> GetAll([FromQuery] TransactionFilterQuery query)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accessibleAccountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId);
        if (accessibleAccountIds.Count == 0)
        {
            return Ok(new
            {
                items = Array.Empty<TransactionResponse>(),
                totalCount = 0,
                page = 1,
                pageSize = Math.Clamp(query.PageSize, 1, 100)
            });
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .Where(x =>
                accessibleAccountIds.Contains(x.AccountId) ||
                (x.DestinationAccountId.HasValue && accessibleAccountIds.Contains(x.DestinationAccountId.Value)));

        if (query.FromDate.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.TransactionDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.TransactionDate <= query.ToDate.Value);
        }

        if (query.AccountId.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.AccountId == query.AccountId.Value || x.DestinationAccountId == query.AccountId.Value);
        }

        if (query.CategoryId.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.CategoryId == query.CategoryId.Value);
        }

        if (query.Type.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.Type == query.Type.Value);
        }

        if (query.MinAmount.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.Amount >= query.MinAmount.Value);
        }

        if (query.MaxAmount.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.Amount <= query.MaxAmount.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = $"%{query.Search.Trim()}%";
            dbQuery = dbQuery.Where(x =>
                (x.Merchant != null && EF.Functions.ILike(x.Merchant, search)) ||
                (x.Note != null && EF.Functions.ILike(x.Note, search)));
        }

        var totalCount = await dbQuery.CountAsync();
        var transactions = await dbQuery
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new
        {
            items = transactions.Select(MapToResponse).ToList(),
            totalCount,
            page,
            pageSize
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionResponse>> GetById(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accessibleAccountIds = await accountAccessService.GetAccessibleAccountIdsAsync(userId);
        if (accessibleAccountIds.Count == 0)
        {
            return NotFound();
        }

        var transaction = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (transaction is null)
        {
            return NotFound();
        }

        var canView = accessibleAccountIds.Contains(transaction.AccountId) ||
                      (transaction.DestinationAccountId.HasValue && accessibleAccountIds.Contains(transaction.DestinationAccountId.Value));

        return !canView ? NotFound() : Ok(MapToResponse(transaction));
    }

    [HttpPost]
    public async Task<ActionResult<TransactionResponse>> Create(TransactionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var transaction = new FinanceTransaction
        {
            UserId = userId,
            AccountId = request.AccountId,
            DestinationAccountId = request.DestinationAccountId,
            Type = request.Type,
            Amount = request.Amount,
            TransactionDate = request.Date,
            CategoryId = request.CategoryId,
            Merchant = request.Merchant?.Trim(),
            Note = request.Note?.Trim(),
            PaymentMethod = request.PaymentMethod?.Trim(),
            Tags = request.Tags ?? []
        };

        await rulesEngineService.ApplyRulesAsync(userId, transaction);

        var validationResult = await ValidateAndResolveAccountsAsync(userId, transaction);
        if (validationResult.Error is not null)
        {
            return validationResult.Error;
        }

        ApplyTransactionEffect(transaction, validationResult.SourceAccount!, validationResult.DestinationAccount);

        context.Transactions.Add(transaction);
        AddAccountActivity(transaction.AccountId, userId, "transaction_created", $"Created {transaction.Type} transaction.");
        if (transaction.Type == TransactionType.Transfer && transaction.DestinationAccountId.HasValue)
        {
            AddAccountActivity(
                transaction.DestinationAccountId.Value,
                userId,
                "transaction_created",
                $"Created transfer transaction from account '{validationResult.SourceAccount!.Name}'.");
        }

        await context.SaveChangesAsync();

        var created = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .FirstAsync(x => x.Id == transaction.Id);

        return CreatedAtAction(nameof(GetById), new { id = transaction.Id }, MapToResponse(created));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransactionResponse>> Update(Guid id, TransactionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var existing = await context.Transactions.FirstOrDefaultAsync(x => x.Id == id);
        if (existing is null)
        {
            return NotFound();
        }

        if (!await accountAccessService.CanEditAccountAsync(userId, existing.AccountId))
        {
            return Forbid();
        }

        var proposed = new FinanceTransaction
        {
            UserId = existing.UserId,
            AccountId = request.AccountId,
            DestinationAccountId = request.DestinationAccountId,
            Type = request.Type,
            Amount = request.Amount,
            TransactionDate = request.Date,
            CategoryId = request.CategoryId,
            Merchant = request.Merchant?.Trim(),
            Note = request.Note?.Trim(),
            PaymentMethod = request.PaymentMethod?.Trim(),
            Tags = request.Tags ?? []
        };

        await rulesEngineService.ApplyRulesAsync(userId, proposed);
        var validationResult = await ValidateAndResolveAccountsAsync(userId, proposed);
        if (validationResult.Error is not null)
        {
            return validationResult.Error;
        }

        var oldSourceAccount = await context.Accounts.FirstAsync(x => x.Id == existing.AccountId);
        var oldDestinationAccount = existing.DestinationAccountId.HasValue
            ? await context.Accounts.FirstOrDefaultAsync(x => x.Id == existing.DestinationAccountId.Value)
            : null;

        RevertTransactionEffect(existing, oldSourceAccount, oldDestinationAccount);

        existing.AccountId = proposed.AccountId;
        existing.DestinationAccountId = proposed.DestinationAccountId;
        existing.Type = proposed.Type;
        existing.Amount = proposed.Amount;
        existing.TransactionDate = proposed.TransactionDate;
        existing.CategoryId = proposed.CategoryId;
        existing.Merchant = proposed.Merchant;
        existing.Note = proposed.Note;
        existing.PaymentMethod = proposed.PaymentMethod;
        existing.Tags = proposed.Tags;
        existing.UpdatedAt = DateTime.UtcNow;

        ApplyTransactionEffect(existing, validationResult.SourceAccount!, validationResult.DestinationAccount);

        AddAccountActivity(existing.AccountId, userId, "transaction_updated", $"Updated {existing.Type} transaction.");
        if (existing.Type == TransactionType.Transfer && existing.DestinationAccountId.HasValue)
        {
            AddAccountActivity(
                existing.DestinationAccountId.Value,
                userId,
                "transaction_updated",
                $"Updated transfer transaction with source account '{validationResult.SourceAccount!.Name}'.");
        }

        await context.SaveChangesAsync();

        var updated = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .FirstAsync(x => x.Id == existing.Id);

        return Ok(MapToResponse(updated));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var transaction = await context.Transactions.FirstOrDefaultAsync(x => x.Id == id);
        if (transaction is null)
        {
            return NotFound();
        }

        if (!await accountAccessService.CanEditAccountAsync(userId, transaction.AccountId))
        {
            return Forbid();
        }

        var sourceAccount = await context.Accounts.FirstAsync(x => x.Id == transaction.AccountId);
        var destinationAccount = transaction.DestinationAccountId.HasValue
            ? await context.Accounts.FirstOrDefaultAsync(x => x.Id == transaction.DestinationAccountId.Value)
            : null;

        RevertTransactionEffect(transaction, sourceAccount, destinationAccount);

        context.Transactions.Remove(transaction);
        AddAccountActivity(transaction.AccountId, userId, "transaction_deleted", $"Deleted {transaction.Type} transaction.");
        if (transaction.Type == TransactionType.Transfer && transaction.DestinationAccountId.HasValue)
        {
            AddAccountActivity(
                transaction.DestinationAccountId.Value,
                userId,
                "transaction_deleted",
                $"Deleted transfer transaction with account '{sourceAccount.Name}'.");
        }

        await context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<(ActionResult? Error, Account? SourceAccount, Account? DestinationAccount)> ValidateAndResolveAccountsAsync(
        Guid userId,
        FinanceTransaction transaction)
    {
        if (transaction.Amount <= 0)
        {
            return (BadRequest(new { message = "Amount must be greater than 0." }), null, null);
        }

        var sourceAccount = await context.Accounts.FirstOrDefaultAsync(x => x.Id == transaction.AccountId);
        if (sourceAccount is null)
        {
            return (NotFound(new { message = "Source account was not found." }), null, null);
        }

        if (!await accountAccessService.CanEditAccountAsync(userId, sourceAccount.Id))
        {
            return (Forbid(), null, null);
        }

        Account? destinationAccount = null;
        if (transaction.Type == TransactionType.Transfer)
        {
            if (!transaction.DestinationAccountId.HasValue)
            {
                return (BadRequest(new { message = "Destination account is required for transfer transactions." }), null, null);
            }

            if (transaction.DestinationAccountId.Value == transaction.AccountId)
            {
                return (BadRequest(new { message = "Source and destination account must be different." }), null, null);
            }

            destinationAccount = await context.Accounts.FirstOrDefaultAsync(x => x.Id == transaction.DestinationAccountId.Value);
            if (destinationAccount is null)
            {
                return (NotFound(new { message = "Destination account was not found." }), null, null);
            }

            if (!await accountAccessService.CanEditAccountAsync(userId, destinationAccount.Id))
            {
                return (Forbid(), null, null);
            }
        }
        else if (!transaction.CategoryId.HasValue)
        {
            return (BadRequest(new { message = "Category is required for income and expense transactions." }), null, null);
        }

        if (transaction.CategoryId.HasValue)
        {
            var categoryExists = await context.Categories.AnyAsync(x =>
                x.Id == transaction.CategoryId.Value &&
                !x.IsArchived &&
                (x.UserId == userId || x.UserId == sourceAccount.UserId || x.UserId == null));

            if (!categoryExists)
            {
                return (NotFound(new { message = "Category was not found." }), null, null);
            }
        }

        return (null, sourceAccount, destinationAccount);
    }

    private static void ApplyTransactionEffect(FinanceTransaction transaction, Account sourceAccount, Account? destinationAccount)
    {
        switch (transaction.Type)
        {
            case TransactionType.Income:
                sourceAccount.CurrentBalance += transaction.Amount;
                break;
            case TransactionType.Expense:
                sourceAccount.CurrentBalance -= transaction.Amount;
                break;
            case TransactionType.Transfer:
                sourceAccount.CurrentBalance -= transaction.Amount;
                if (destinationAccount is not null)
                {
                    destinationAccount.CurrentBalance += transaction.Amount;
                }

                break;
        }

        sourceAccount.LastUpdatedAt = DateTime.UtcNow;
        if (destinationAccount is not null)
        {
            destinationAccount.LastUpdatedAt = DateTime.UtcNow;
        }
    }

    private static void RevertTransactionEffect(FinanceTransaction transaction, Account sourceAccount, Account? destinationAccount)
    {
        switch (transaction.Type)
        {
            case TransactionType.Income:
                sourceAccount.CurrentBalance -= transaction.Amount;
                break;
            case TransactionType.Expense:
                sourceAccount.CurrentBalance += transaction.Amount;
                break;
            case TransactionType.Transfer:
                sourceAccount.CurrentBalance += transaction.Amount;
                if (destinationAccount is not null)
                {
                    destinationAccount.CurrentBalance -= transaction.Amount;
                }

                break;
        }

        sourceAccount.LastUpdatedAt = DateTime.UtcNow;
        if (destinationAccount is not null)
        {
            destinationAccount.LastUpdatedAt = DateTime.UtcNow;
        }
    }

    private void AddAccountActivity(Guid accountId, Guid userId, string action, string description)
    {
        context.AccountActivities.Add(new AccountActivity
        {
            AccountId = accountId,
            UserId = userId,
            Action = action,
            Description = description,
            CreatedAt = DateTime.UtcNow
        });
    }

    private static TransactionResponse MapToResponse(FinanceTransaction transaction)
    {
        return new TransactionResponse(
            transaction.Id,
            transaction.Type,
            transaction.Amount,
            transaction.TransactionDate,
            transaction.AccountId,
            transaction.Account?.Name,
            transaction.DestinationAccountId,
            transaction.DestinationAccount?.Name,
            transaction.CategoryId,
            transaction.Category?.Name,
            transaction.Merchant,
            transaction.Note,
            transaction.PaymentMethod,
            transaction.Tags,
            transaction.CreatedAt,
            transaction.UpdatedAt
        );
    }
}
