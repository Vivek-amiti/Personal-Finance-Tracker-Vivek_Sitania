using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Goals;

public sealed record GoalRequest(
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    DateOnly? TargetDate,
    Guid? LinkedAccountId,
    string? Icon,
    string? Color,
    GoalStatus Status = GoalStatus.Active
);

public sealed record GoalContributionRequest(
    decimal Amount,
    Guid? AccountId,
    DateOnly? Date,
    string? Note
);

public sealed record GoalResponse(
    Guid Id,
    string Name,
    decimal TargetAmount,
    decimal CurrentAmount,
    DateOnly? TargetDate,
    Guid? LinkedAccountId,
    string? LinkedAccountName,
    string? Icon,
    string? Color,
    GoalStatus Status,
    decimal ProgressPercent
);
