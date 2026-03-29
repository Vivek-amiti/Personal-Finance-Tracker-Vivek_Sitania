using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Accounts;

public sealed record AccountRequest(
    string Name,
    AccountType Type,
    decimal OpeningBalance,
    string? InstitutionName
);

public sealed record AccountResponse(
    Guid Id,
    string Name,
    AccountType Type,
    decimal OpeningBalance,
    decimal CurrentBalance,
    string? InstitutionName,
    DateTime CreatedAt,
    DateTime LastUpdatedAt,
    AccountMemberRole CurrentUserRole
);

public sealed record TransferRequest(
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount,
    DateOnly? Date,
    string? Note
);

public sealed record InviteMemberRequest(
    string Email,
    AccountMemberRole Role
);

public sealed record AccountMemberResponse(
    Guid UserId,
    string Email,
    string? DisplayName,
    AccountMemberRole Role,
    bool IsOwner
);

public sealed record UpdateMemberRoleRequest(AccountMemberRole Role);

public sealed record AccountActivityResponse(
    Guid Id,
    Guid UserId,
    string Email,
    string? DisplayName,
    string Action,
    string Description,
    DateTime CreatedAt
);
