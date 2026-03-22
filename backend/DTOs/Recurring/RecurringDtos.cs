using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Recurring;

public sealed record RecurringTransactionRequest(
    string Title,
    TransactionType Type,
    decimal Amount,
    Guid? CategoryId,
    Guid? AccountId,
    RecurringFrequency Frequency,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? NextRunDate,
    bool AutoCreateTransaction,
    bool IsPaused
);

public sealed record RecurringTransactionResponse(
    Guid Id,
    string Title,
    TransactionType Type,
    decimal Amount,
    Guid? CategoryId,
    string? CategoryName,
    Guid? AccountId,
    string? AccountName,
    RecurringFrequency Frequency,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly NextRunDate,
    bool AutoCreateTransaction,
    bool IsPaused
);

public sealed record RecurringPauseRequest(bool IsPaused);
