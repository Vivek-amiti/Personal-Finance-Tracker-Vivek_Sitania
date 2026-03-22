using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.DTOs.Transactions;

public sealed record TransactionRequest(
    TransactionType Type,
    decimal Amount,
    DateOnly Date,
    Guid AccountId,
    Guid? DestinationAccountId,
    Guid? CategoryId,
    string? Merchant,
    string? Note,
    string? PaymentMethod,
    List<string>? Tags
);

public sealed class TransactionFilterQuery
{
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? AccountId { get; init; }
    public TransactionType? Type { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record TransactionResponse(
    Guid Id,
    TransactionType Type,
    decimal Amount,
    DateOnly Date,
    Guid AccountId,
    string? AccountName,
    Guid? DestinationAccountId,
    string? DestinationAccountName,
    Guid? CategoryId,
    string? CategoryName,
    string? Merchant,
    string? Note,
    string? PaymentMethod,
    IReadOnlyCollection<string> Tags,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
