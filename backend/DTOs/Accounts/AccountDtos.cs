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
    DateTime LastUpdatedAt
);

public sealed record TransferRequest(
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount,
    DateOnly? Date,
    string? Note
);
