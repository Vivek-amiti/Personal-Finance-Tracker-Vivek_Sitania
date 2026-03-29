using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public class AccountAccessService(AppDbContext context) : IAccountAccessService
{
    public async Task<IReadOnlyCollection<Guid>> GetAccessibleAccountIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var roles = await GetAccessibleAccountRolesAsync(userId, cancellationToken);
        return roles.Keys.ToList();
    }

    public async Task<IDictionary<Guid, AccountMemberRole>> GetAccessibleAccountRolesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var ownedAccountIds = await context.Accounts
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var membershipRows = await context.AccountMembers
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new { x.AccountId, x.Role })
            .ToListAsync(cancellationToken);

        var roles = new Dictionary<Guid, AccountMemberRole>();
        foreach (var member in membershipRows)
        {
            roles[member.AccountId] = member.Role;
        }

        foreach (var accountId in ownedAccountIds)
        {
            roles[accountId] = AccountMemberRole.Owner;
        }

        return roles;
    }

    public async Task<AccountMemberRole?> GetRoleAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default)
    {
        var isOwner = await context.Accounts
            .AsNoTracking()
            .AnyAsync(x => x.Id == accountId && x.UserId == userId, cancellationToken);
        if (isOwner)
        {
            return AccountMemberRole.Owner;
        }

        var membershipRole = await context.AccountMembers
            .AsNoTracking()
            .Where(x => x.AccountId == accountId && x.UserId == userId)
            .Select(x => (AccountMemberRole?)x.Role)
            .FirstOrDefaultAsync(cancellationToken);

        return membershipRole;
    }

    public async Task<bool> CanViewAccountAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default)
    {
        var role = await GetRoleAsync(userId, accountId, cancellationToken);
        return role.HasValue;
    }

    public async Task<bool> CanEditAccountAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default)
    {
        var role = await GetRoleAsync(userId, accountId, cancellationToken);
        return role is AccountMemberRole.Owner or AccountMemberRole.Editor;
    }

    public async Task<bool> CanManageMembersAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default)
    {
        var role = await GetRoleAsync(userId, accountId, cancellationToken);
        return role == AccountMemberRole.Owner;
    }
}
