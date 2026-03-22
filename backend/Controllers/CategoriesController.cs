using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Categories;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Controllers;

[Authorize]
[Route("api/[controller]")]
public class CategoriesController(AppDbContext context) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<CategoryResponse>>> GetAll()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var categories = await context.Categories
            .AsNoTracking()
            .Where(x => x.UserId == null || x.UserId == userId)
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Name)
            .Select(x => new CategoryResponse(
                x.Id,
                x.UserId,
                x.Name,
                x.Type,
                x.Color,
                x.Icon,
                x.IsArchived))
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Category name is required." });
        }

        var category = new Category
        {
            UserId = userId,
            Name = request.Name.Trim(),
            Type = request.Type,
            Color = request.Color,
            Icon = request.Icon,
            IsArchived = request.IsArchived
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new CategoryResponse(
            category.Id,
            category.UserId,
            category.Name,
            category.Type,
            category.Color,
            category.Icon,
            category.IsArchived));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Update(Guid id, CategoryRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var category = await context.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (category is null)
        {
            return NotFound();
        }

        if (category.UserId is null)
        {
            return BadRequest(new { message = "Default categories cannot be edited." });
        }

        if (category.UserId != userId)
        {
            return Forbid();
        }

        category.Name = request.Name.Trim();
        category.Type = request.Type;
        category.Color = request.Color;
        category.Icon = request.Icon;
        category.IsArchived = request.IsArchived;

        await context.SaveChangesAsync();

        return Ok(new CategoryResponse(
            category.Id,
            category.UserId,
            category.Name,
            category.Type,
            category.Color,
            category.Icon,
            category.IsArchived));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var category = await context.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (category is null)
        {
            return NotFound();
        }

        if (category.UserId is null)
        {
            return BadRequest(new { message = "Default categories cannot be deleted." });
        }

        if (category.UserId != userId)
        {
            return Forbid();
        }

        context.Categories.Remove(category);
        await context.SaveChangesAsync();

        return NoContent();
    }
}
