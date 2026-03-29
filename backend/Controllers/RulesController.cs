using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Rules;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class RulesController(AppDbContext context) : ApiControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<RuleResponse>>> GetAll()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var rules = await context.Rules
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.Priority)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();

        return Ok(rules.Select(MapToResponse).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<RuleResponse>> Create(RuleRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = ValidateRuleRequest(request);
        if (validation is not null)
        {
            return validation;
        }

        var now = DateTime.UtcNow;
        var entity = new Rule
        {
            UserId = userId,
            Name = request.Name.Trim(),
            ConditionJson = JsonSerializer.Serialize(request.Condition, JsonOptions),
            ActionJson = JsonSerializer.Serialize(request.Action, JsonOptions),
            IsActive = request.IsActive,
            Priority = request.Priority,
            CreatedAt = now,
            UpdatedAt = now
        };

        context.Rules.Add(entity);
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), MapToResponse(entity));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RuleResponse>> Update(Guid id, RuleRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = ValidateRuleRequest(request);
        if (validation is not null)
        {
            return validation;
        }

        var entity = await context.Rules.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (entity is null)
        {
            return NotFound();
        }

        entity.Name = request.Name.Trim();
        entity.ConditionJson = JsonSerializer.Serialize(request.Condition, JsonOptions);
        entity.ActionJson = JsonSerializer.Serialize(request.Action, JsonOptions);
        entity.IsActive = request.IsActive;
        entity.Priority = request.Priority;
        entity.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
        return Ok(MapToResponse(entity));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var entity = await context.Rules.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (entity is null)
        {
            return NotFound();
        }

        context.Rules.Remove(entity);
        await context.SaveChangesAsync();
        return NoContent();
    }

    private ActionResult? ValidateRuleRequest(RuleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Rule name is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Condition.Value))
        {
            return BadRequest(new { message = "Rule condition value is required." });
        }

        if (string.IsNullOrWhiteSpace(request.Action.Value))
        {
            return BadRequest(new { message = "Rule action value is required." });
        }

        if (request.Condition.Field == RuleField.Amount &&
            request.Condition.Operator is RuleOperator.Contains or RuleOperator.StartsWith or RuleOperator.EndsWith)
        {
            return BadRequest(new { message = "Amount conditions only support Equals, GreaterThan, or LessThan operators." });
        }

        return null;
    }

    private static RuleResponse MapToResponse(Rule rule)
    {
        var condition = Deserialize<RuleConditionDto>(rule.ConditionJson) ?? new RuleConditionDto(RuleField.Note, RuleOperator.Contains, string.Empty);
        var action = Deserialize<RuleActionDto>(rule.ActionJson) ?? new RuleActionDto(RuleActionType.AddTag, string.Empty);

        return new RuleResponse(
            rule.Id,
            rule.Name,
            condition,
            action,
            rule.IsActive,
            rule.Priority,
            rule.CreatedAt,
            rule.UpdatedAt);
    }

    private static T? Deserialize<T>(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch
        {
            return default;
        }
    }
}
