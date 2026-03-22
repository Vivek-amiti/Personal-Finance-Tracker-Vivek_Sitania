using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Transactions;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class TransactionsController(AppDbContext context) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult> GetAll([FromQuery] TransactionFilterQuery query)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var dbQuery = context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .Where(x => x.UserId == userId);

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

        var transaction = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        return transaction is null ? NotFound() : Ok(MapToResponse(transaction));
    }

    [HttpPost]
    public async Task<ActionResult<TransactionResponse>> Create(TransactionRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validationError = await ValidateTransactionRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var sourceAccount = await context.Accounts.FirstAsync(x => x.Id == request.AccountId && x.UserId == userId);
        Account? destinationAccount = null;
        if (request.DestinationAccountId.HasValue)
        {
            destinationAccount = await context.Accounts.FirstAsync(x => x.Id == request.DestinationAccountId.Value && x.UserId == userId);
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

        ApplyTransactionEffect(transaction, sourceAccount, destinationAccount);

        context.Transactions.Add(transaction);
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

        var transaction = await context.Transactions.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (transaction is null)
        {
            return NotFound();
        }

        var validationError = await ValidateTransactionRequest(userId, request);
        if (validationError is not null)
        {
            return validationError;
        }

        var oldSourceAccount = await context.Accounts.FirstAsync(x => x.Id == transaction.AccountId && x.UserId == userId);
        var oldDestinationAccount = transaction.DestinationAccountId.HasValue
            ? await context.Accounts.FirstOrDefaultAsync(x => x.Id == transaction.DestinationAccountId.Value && x.UserId == userId)
            : null;

        RevertTransactionEffect(transaction, oldSourceAccount, oldDestinationAccount);

        var newSourceAccount = await context.Accounts.FirstAsync(x => x.Id == request.AccountId && x.UserId == userId);
        Account? newDestinationAccount = null;
        if (request.DestinationAccountId.HasValue)
        {
            newDestinationAccount = await context.Accounts.FirstAsync(x => x.Id == request.DestinationAccountId.Value && x.UserId == userId);
        }

        transaction.AccountId = request.AccountId;
        transaction.DestinationAccountId = request.DestinationAccountId;
        transaction.Type = request.Type;
        transaction.Amount = request.Amount;
        transaction.TransactionDate = request.Date;
        transaction.CategoryId = request.CategoryId;
        transaction.Merchant = request.Merchant?.Trim();
        transaction.Note = request.Note?.Trim();
        transaction.PaymentMethod = request.PaymentMethod?.Trim();
        transaction.Tags = request.Tags ?? [];
        transaction.UpdatedAt = DateTime.UtcNow;

        ApplyTransactionEffect(transaction, newSourceAccount, newDestinationAccount);

        await context.SaveChangesAsync();

        var updated = await context.Transactions
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.DestinationAccount)
            .Include(x => x.Category)
            .FirstAsync(x => x.Id == transaction.Id);

        return Ok(MapToResponse(updated));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var transaction = await context.Transactions.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (transaction is null)
        {
            return NotFound();
        }

        var sourceAccount = await context.Accounts.FirstAsync(x => x.Id == transaction.AccountId && x.UserId == userId);
        var destinationAccount = transaction.DestinationAccountId.HasValue
            ? await context.Accounts.FirstOrDefaultAsync(x => x.Id == transaction.DestinationAccountId.Value && x.UserId == userId)
            : null;

        RevertTransactionEffect(transaction, sourceAccount, destinationAccount);

        context.Transactions.Remove(transaction);
        await context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<ActionResult?> ValidateTransactionRequest(Guid userId, TransactionRequest request)
    {
        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Amount must be greater than 0." });
        }

        if (request.Type == TransactionType.Transfer)
        {
            if (!request.DestinationAccountId.HasValue)
            {
                return BadRequest(new { message = "Destination account is required for transfer transactions." });
            }

            if (request.DestinationAccountId.Value == request.AccountId)
            {
                return BadRequest(new { message = "Source and destination account must be different." });
            }
        }
        else
        {
            if (!request.CategoryId.HasValue)
            {
                return BadRequest(new { message = "Category is required for income and expense transactions." });
            }
        }

        var sourceExists = await context.Accounts.AnyAsync(x => x.Id == request.AccountId && x.UserId == userId);
        if (!sourceExists)
        {
            return NotFound(new { message = "Source account was not found." });
        }

        if (request.DestinationAccountId.HasValue)
        {
            var destinationExists = await context.Accounts.AnyAsync(x => x.Id == request.DestinationAccountId.Value && x.UserId == userId);
            if (!destinationExists)
            {
                return NotFound(new { message = "Destination account was not found." });
            }
        }

        if (request.CategoryId.HasValue)
        {
            var categoryExists = await context.Categories.AnyAsync(x =>
                x.Id == request.CategoryId.Value &&
                (x.UserId == userId || x.UserId == null) &&
                !x.IsArchived);
            if (!categoryExists)
            {
                return NotFound(new { message = "Category was not found." });
            }
        }

        return null;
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
