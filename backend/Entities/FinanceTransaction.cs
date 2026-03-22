namespace PersonalFinanceTracker.Api.Entities;

public class FinanceTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid? DestinationAccountId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public DateOnly TransactionDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public Guid? CategoryId { get; set; }
    public string? Note { get; set; }
    public string? Merchant { get; set; }
    public string? PaymentMethod { get; set; }
    public Guid? RecurringTransactionId { get; set; }
    public List<string> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Account Account { get; set; } = null!;
    public Account? DestinationAccount { get; set; }
    public Category? Category { get; set; }
    public RecurringTransaction? RecurringTransaction { get; set; }
}
