namespace PersonalFinanceTracker.Api.Entities;

public class Account
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal CurrentBalance { get; set; }
    public string? InstitutionName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public ICollection<FinanceTransaction> SourceTransactions { get; set; } = new List<FinanceTransaction>();
    public ICollection<FinanceTransaction> DestinationTransactions { get; set; } = new List<FinanceTransaction>();
    public ICollection<Goal> LinkedGoals { get; set; } = new List<Goal>();
    public ICollection<AccountMember> Members { get; set; } = new List<AccountMember>();
    public ICollection<AccountActivity> Activities { get; set; } = new List<AccountActivity>();
}
