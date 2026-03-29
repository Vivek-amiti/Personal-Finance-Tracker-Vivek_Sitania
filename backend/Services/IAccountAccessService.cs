using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public interface IAccountAccessService
{
    Task<IReadOnlyCollection<Guid>> GetAccessibleAccountIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IDictionary<Guid, AccountMemberRole>> GetAccessibleAccountRolesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<AccountMemberRole?> GetRoleAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default);
    Task<bool> CanViewAccountAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default);
    Task<bool> CanEditAccountAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default);
    Task<bool> CanManageMembersAsync(Guid userId, Guid accountId, CancellationToken cancellationToken = default);
}
