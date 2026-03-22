using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Categories;

public sealed record CategoryRequest(
    string Name,
    CategoryType Type,
    string? Color,
    string? Icon,
    bool IsArchived = false
);

public sealed record CategoryResponse(
    Guid Id,
    Guid? UserId,
    string Name,
    CategoryType Type,
    string? Color,
    string? Icon,
    bool IsArchived
);
