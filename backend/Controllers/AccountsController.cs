using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Accounts;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class AccountsController(AppDbContext context, IAccountAccessService accountAccessService) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AccountResponse>>> GetAll()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var roles = await accountAccessService.GetAccessibleAccountRolesAsync(userId);
        if (roles.Count == 0)
        {
            return Ok(Array.Empty<AccountResponse>());
        }

        var accounts = await context.Accounts
            .AsNoTracking()
            .Where(x => roles.Keys.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync();

        return Ok(accounts.Select(x =>
        {
            var role = roles.TryGetValue(x.Id, out var existingRole) ? existingRole : AccountMemberRole.Viewer;
            return MapToResponse(x, role);
        }).ToList());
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
        context.AccountMembers.Add(new AccountMember
        {
            AccountId = account.Id,
            UserId = userId,
            Role = AccountMemberRole.Owner,
            InvitedByUserId = userId,
            CreatedAt = now
        });
        AddAccountActivity(account.Id, userId, "account_created", $"Created account '{account.Name}'.");
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), MapToResponse(account, AccountMemberRole.Owner));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AccountResponse>> Update(Guid id, AccountRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var account = await context.Accounts.FirstOrDefaultAsync(x => x.Id == id);
        if (account is null)
        {
            return NotFound();
        }

        if (account.UserId != userId)
        {
            return Forbid();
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

        AddAccountActivity(account.Id, userId, "account_updated", $"Updated account '{account.Name}'.");
        await context.SaveChangesAsync();

        return Ok(MapToResponse(account, AccountMemberRole.Owner));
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

        var source = await context.Accounts.FirstOrDefaultAsync(x => x.Id == request.FromAccountId);
        var destination = await context.Accounts.FirstOrDefaultAsync(x => x.Id == request.ToAccountId);

        if (source is null || destination is null)
        {
            return NotFound(new { message = "One or both accounts were not found." });
        }

        var canEditSource = await accountAccessService.CanEditAccountAsync(userId, source.Id);
        var canEditDestination = await accountAccessService.CanEditAccountAsync(userId, destination.Id);
        if (!canEditSource || !canEditDestination)
        {
            return Forbid();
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
        AddAccountActivity(source.Id, userId, "transfer_out", $"Transferred {request.Amount:0.00} to '{destination.Name}'.");
        AddAccountActivity(destination.Id, userId, "transfer_in", $"Received {request.Amount:0.00} from '{source.Name}'.");
        await context.SaveChangesAsync();

        return Ok(new { message = "Transfer successful.", transactionId = transfer.Id });
    }

    [HttpPost("{id:guid}/invite")]
    public async Task<ActionResult<AccountMemberResponse>> Invite(Guid id, InviteMemberRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!await accountAccessService.CanManageMembersAsync(userId, id))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        if (request.Role == AccountMemberRole.Owner)
        {
            return BadRequest(new { message = "Owner role cannot be assigned through invite." });
        }

        var account = await context.Accounts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (account is null)
        {
            return NotFound(new { message = "Account not found." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var invitedUser = await context.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (invitedUser is null)
        {
            return NotFound(new { message = "User with this email was not found." });
        }

        if (invitedUser.Id == account.UserId)
        {
            return BadRequest(new { message = "Account owner is already a member." });
        }

        var membership = await context.AccountMembers.FirstOrDefaultAsync(x => x.AccountId == id && x.UserId == invitedUser.Id);
        if (membership is null)
        {
            membership = new AccountMember
            {
                AccountId = id,
                UserId = invitedUser.Id,
                Role = request.Role,
                InvitedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            };
            context.AccountMembers.Add(membership);
        }
        else
        {
            membership.Role = request.Role;
        }

        AddAccountActivity(id, userId, "member_invited", $"Added or updated member '{invitedUser.Email}' with role {request.Role}.");
        await context.SaveChangesAsync();

        return Ok(new AccountMemberResponse(
            invitedUser.Id,
            invitedUser.Email,
            invitedUser.DisplayName,
            membership.Role,
            false));
    }

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<IReadOnlyCollection<AccountMemberResponse>>> GetMembers(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!await accountAccessService.CanViewAccountAsync(userId, id))
        {
            return Forbid();
        }

        var account = await context.Accounts
            .AsNoTracking()
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (account is null)
        {
            return NotFound();
        }

        var memberships = await context.AccountMembers
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.AccountId == id && x.UserId != account.UserId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();

        var result = new List<AccountMemberResponse>
        {
            new(
                account.UserId,
                account.User.Email,
                account.User.DisplayName,
                AccountMemberRole.Owner,
                true)
        };

        result.AddRange(memberships.Select(x => new AccountMemberResponse(
            x.UserId,
            x.User.Email,
            x.User.DisplayName,
            x.Role,
            false)));

        return Ok(result);
    }

    [HttpPut("{id:guid}/members/{memberUserId:guid}")]
    public async Task<ActionResult<AccountMemberResponse>> UpdateMemberRole(Guid id, Guid memberUserId, UpdateMemberRoleRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!await accountAccessService.CanManageMembersAsync(userId, id))
        {
            return Forbid();
        }

        if (request.Role == AccountMemberRole.Owner)
        {
            return BadRequest(new { message = "Owner role cannot be assigned through this endpoint." });
        }

        var account = await context.Accounts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (account is null)
        {
            return NotFound(new { message = "Account not found." });
        }

        if (memberUserId == account.UserId)
        {
            return BadRequest(new { message = "Cannot change account owner role." });
        }

        var membership = await context.AccountMembers
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.AccountId == id && x.UserId == memberUserId);
        if (membership is null)
        {
            return NotFound(new { message = "Account member not found." });
        }

        membership.Role = request.Role;
        AddAccountActivity(id, userId, "member_role_updated", $"Updated role for '{membership.User.Email}' to {request.Role}.");
        await context.SaveChangesAsync();

        return Ok(new AccountMemberResponse(
            membership.UserId,
            membership.User.Email,
            membership.User.DisplayName,
            membership.Role,
            false));
    }

    [HttpGet("{id:guid}/activities")]
    public async Task<ActionResult<IReadOnlyCollection<AccountActivityResponse>>> GetActivities(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!await accountAccessService.CanViewAccountAsync(userId, id))
        {
            return Forbid();
        }

        var activities = await context.AccountActivities
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.AccountId == id)
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .Select(x => new AccountActivityResponse(
                x.Id,
                x.UserId,
                x.User.Email,
                x.User.DisplayName,
                x.Action,
                x.Description,
                x.CreatedAt))
            .ToListAsync();

        return Ok(activities);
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

    private static AccountResponse MapToResponse(Account account, AccountMemberRole role)
    {
        return new AccountResponse(
            account.Id,
            account.Name,
            account.Type,
            account.OpeningBalance,
            account.CurrentBalance,
            account.InstitutionName,
            account.CreatedAt,
            account.LastUpdatedAt,
            role
        );
    }
}
