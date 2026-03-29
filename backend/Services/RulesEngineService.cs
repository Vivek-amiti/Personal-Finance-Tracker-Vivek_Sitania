using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Rules;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public class RulesEngineService(AppDbContext context, ILogger<RulesEngineService> logger) : IRulesEngineService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ApplyRulesAsync(Guid userId, FinanceTransaction transaction, CancellationToken cancellationToken = default)
    {
        var activeRules = await context.Rules
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.IsActive)
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        if (activeRules.Count == 0)
        {
            return;
        }

        foreach (var rule in activeRules)
        {
            RuleConditionDto? condition;
            RuleActionDto? action;

            try
            {
                condition = JsonSerializer.Deserialize<RuleConditionDto>(rule.ConditionJson, JsonOptions);
                action = JsonSerializer.Deserialize<RuleActionDto>(rule.ActionJson, JsonOptions);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to parse rule payload for rule {RuleId}", rule.Id);
                continue;
            }

            if (condition is null || action is null)
            {
                continue;
            }

            if (!await EvaluateConditionAsync(userId, transaction, condition, cancellationToken))
            {
                continue;
            }

            await ApplyActionAsync(userId, transaction, action, cancellationToken);
        }
    }

    private async Task<bool> EvaluateConditionAsync(
        Guid userId,
        FinanceTransaction transaction,
        RuleConditionDto condition,
        CancellationToken cancellationToken)
    {
        var value = condition.Value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (condition.Field)
        {
            case RuleField.Amount:
                if (!decimal.TryParse(value, out var amountValue))
                {
                    return false;
                }

                return condition.Operator switch
                {
                    RuleOperator.Equals => transaction.Amount == amountValue,
                    RuleOperator.GreaterThan => transaction.Amount > amountValue,
                    RuleOperator.LessThan => transaction.Amount < amountValue,
                    _ => false
                };

            case RuleField.Type:
                return CompareString(transaction.Type.ToString(), condition.Operator, value);

            case RuleField.Merchant:
                return CompareString(transaction.Merchant, condition.Operator, value);

            case RuleField.Note:
                return CompareString(transaction.Note, condition.Operator, value);

            case RuleField.Category:
                if (!transaction.CategoryId.HasValue)
                {
                    return false;
                }

                if (Guid.TryParse(value, out var categoryId))
                {
                    return condition.Operator == RuleOperator.Equals && transaction.CategoryId == categoryId;
                }

                var categoryName = await context.Categories
                    .AsNoTracking()
                    .Where(x =>
                        x.Id == transaction.CategoryId.Value &&
                        (x.UserId == userId || x.UserId == null))
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync(cancellationToken);

                return CompareString(categoryName, condition.Operator, value);

            default:
                return false;
        }
    }

    private async Task ApplyActionAsync(
        Guid userId,
        FinanceTransaction transaction,
        RuleActionDto action,
        CancellationToken cancellationToken)
    {
        var value = action.Value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        switch (action.Type)
        {
            case RuleActionType.SetCategory:
                if (transaction.Type == TransactionType.Transfer)
                {
                    return;
                }

                var expectedType = transaction.Type == TransactionType.Income ? CategoryType.Income : CategoryType.Expense;
                var category = await ResolveCategoryAsync(userId, value, expectedType, cancellationToken);
                if (category is not null)
                {
                    transaction.CategoryId = category.Id;
                }

                break;

            case RuleActionType.AddTag:
                var tags = transaction.Tags ?? [];
                if (!tags.Any(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)))
                {
                    tags.Add(value);
                }

                transaction.Tags = tags;
                break;

            case RuleActionType.TriggerAlert:
                var alertTag = $"alert:{value.ToLowerInvariant()}";
                var existingTags = transaction.Tags ?? [];
                if (!existingTags.Any(x => string.Equals(x, alertTag, StringComparison.OrdinalIgnoreCase)))
                {
                    existingTags.Add(alertTag);
                }

                transaction.Tags = existingTags;
                transaction.Note = string.IsNullOrWhiteSpace(transaction.Note)
                    ? $"Rule alert: {value}"
                    : $"{transaction.Note} | Rule alert: {value}";
                break;
        }
    }

    private async Task<Category?> ResolveCategoryAsync(
        Guid userId,
        string value,
        CategoryType expectedType,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(value, out var categoryId))
        {
            return await context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Id == categoryId &&
                    x.Type == expectedType &&
                    !x.IsArchived &&
                    (x.UserId == userId || x.UserId == null), cancellationToken);
        }

        return await context.Categories
            .AsNoTracking()
            .Where(x =>
                x.Type == expectedType &&
                !x.IsArchived &&
                (x.UserId == userId || x.UserId == null))
            .OrderByDescending(x => x.UserId == userId)
            .FirstOrDefaultAsync(x => x.Name.ToLower() == value.ToLower(), cancellationToken);
    }

    private static bool CompareString(string? source, RuleOperator @operator, string value)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return false;
        }

        return @operator switch
        {
            RuleOperator.Equals => string.Equals(source, value, StringComparison.OrdinalIgnoreCase),
            RuleOperator.Contains => source.Contains(value, StringComparison.OrdinalIgnoreCase),
            RuleOperator.StartsWith => source.StartsWith(value, StringComparison.OrdinalIgnoreCase),
            RuleOperator.EndsWith => source.EndsWith(value, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }
}
