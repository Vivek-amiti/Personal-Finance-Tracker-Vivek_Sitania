namespace PersonalFinanceTracker.Api.Entities;

public class RecurringTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? AccountId { get; set; }
    public RecurringFrequency Frequency { get; set; }
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public DateOnly? EndDate { get; set; }
    public DateOnly NextRunDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
    public bool AutoCreateTransaction { get; set; } = true;
    public bool IsPaused { get; set; }

    public User User { get; set; } = null!;
    public Category? Category { get; set; }
    public Account? Account { get; set; }
    public ICollection<FinanceTransaction> Transactions { get; set; } = new List<FinanceTransaction>();
}
