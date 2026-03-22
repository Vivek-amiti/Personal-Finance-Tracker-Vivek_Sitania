using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Accounts;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class AccountsController(AppDbContext context) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AccountResponse>>> GetAll()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var accounts = await context.Accounts
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Name)
            .ToListAsync();

        return Ok(accounts.Select(MapToResponse).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<AccountResponse>> Create(AccountRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Account name is required." });
        }

        var now = DateTime.UtcNow;
        var account = new Account
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Type = request.Type,
            OpeningBalance = request.OpeningBalance,
            CurrentBalance = request.OpeningBalance,
            InstitutionName = request.InstitutionName,
            CreatedAt = now,
            LastUpdatedAt = now
        };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), MapToResponse(account));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AccountResponse>> Update(Guid id, AccountRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var account = await context.Accounts.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (account is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Account name is required." });
        }

        var openingDiff = request.OpeningBalance - account.OpeningBalance;
        account.Name = request.Name.Trim();
        account.Type = request.Type;
        account.OpeningBalance = request.OpeningBalance;
        account.CurrentBalance += openingDiff;
        account.InstitutionName = request.InstitutionName;
        account.LastUpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        return Ok(MapToResponse(account));
    }

    [HttpPost("transfer")]
    public async Task<ActionResult> Transfer(TransferRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "Transfer amount must be greater than 0." });
        }

        if (request.FromAccountId == request.ToAccountId)
        {
            return BadRequest(new { message = "Source and destination account must be different." });
        }

        var source = await context.Accounts.FirstOrDefaultAsync(x => x.Id == request.FromAccountId && x.UserId == userId);
        var destination = await context.Accounts.FirstOrDefaultAsync(x => x.Id == request.ToAccountId && x.UserId == userId);

        if (source is null || destination is null)
        {
            return NotFound(new { message = "One or both accounts were not found." });
        }

        if (source.CurrentBalance < request.Amount)
        {
            return BadRequest(new { message = "Insufficient balance in source account." });
        }

        var now = DateTime.UtcNow;
        source.CurrentBalance -= request.Amount;
        source.LastUpdatedAt = now;
        destination.CurrentBalance += request.Amount;
        destination.LastUpdatedAt = now;

        var transfer = new FinanceTransaction
        {
            UserId = userId,
            AccountId = source.Id,
            DestinationAccountId = destination.Id,
            Type = TransactionType.Transfer,
            Amount = request.Amount,
            TransactionDate = request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Merchant = "Internal Transfer",
            Note = request.Note,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Transactions.Add(transfer);
        await context.SaveChangesAsync();

        return Ok(new { message = "Transfer successful.", transactionId = transfer.Id });
    }

    private static AccountResponse MapToResponse(Account account)
    {
        return new AccountResponse(
            account.Id,
            account.Name,
            account.Type,
            account.OpeningBalance,
            account.CurrentBalance,
            account.InstitutionName,
            account.CreatedAt,
            account.LastUpdatedAt
        );
    }
}
