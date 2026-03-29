using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Rules;

public sealed record RuleConditionDto(
    RuleField Field,
    RuleOperator Operator,
    string Value
);

public sealed record RuleActionDto(
    RuleActionType Type,
    string Value
);

public sealed record RuleRequest(
    string Name,
    RuleConditionDto Condition,
    RuleActionDto Action,
    bool IsActive,
    int Priority = 0
);

public sealed record RuleResponse(
    Guid Id,
    string Name,
    RuleConditionDto Condition,
    RuleActionDto Action,
    bool IsActive,
    int Priority,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
