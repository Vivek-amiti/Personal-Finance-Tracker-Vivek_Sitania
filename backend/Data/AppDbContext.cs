using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FinanceTransaction> Transactions => Set<FinanceTransaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();
    public DbSet<Rule> Rules => Set<Rule>();
    public DbSet<AccountMember> AccountMembers => Set<AccountMember>();
    public DbSet<AccountActivity> AccountActivities => Set<AccountActivity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(255).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.DisplayName).HasMaxLength(120);
            entity.Property(x => x.PasswordResetToken).HasMaxLength(128);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("accounts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(x => x.OpeningBalance).HasPrecision(12, 2);
            entity.Property(x => x.CurrentBalance).HasPrecision(12, 2);
            entity.Property(x => x.InstitutionName).HasMaxLength(120);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.User)
                .WithMany(x => x.Accounts)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Color).HasMaxLength(20);
            entity.Property(x => x.Icon).HasMaxLength(50);
            entity.Property(x => x.IsArchived).HasDefaultValue(false);

            entity.HasOne(x => x.User)
                .WithMany(x => x.Categories)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasData(BuildDefaultCategories());
        });

        modelBuilder.Entity<FinanceTransaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.Merchant).HasMaxLength(200);
            entity.Property(x => x.PaymentMethod).HasMaxLength(50);
            entity.Property(x => x.Tags).HasColumnType("text[]");
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.User)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Account)
                .WithMany(x => x.SourceTransactions)
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.DestinationAccount)
                .WithMany(x => x.DestinationTransactions)
                .HasForeignKey(x => x.DestinationAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.RecurringTransaction)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.RecurringTransactionId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Budget>(entity =>
        {
            entity.ToTable("budgets");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.AlertThresholdPercent).HasDefaultValue(80);
            entity.HasIndex(x => new { x.UserId, x.CategoryId, x.Month, x.Year }).IsUnique();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Budgets)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Budgets)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Goal>(entity =>
        {
            entity.ToTable("goals");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.TargetAmount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.CurrentAmount).HasPrecision(12, 2);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Goals)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.LinkedAccount)
                .WithMany(x => x.LinkedGoals)
                .HasForeignKey(x => x.LinkedAccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RecurringTransaction>(entity =>
        {
            entity.ToTable("recurring_transactions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
            entity.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.AutoCreateTransaction).HasDefaultValue(true);

            entity.HasOne(x => x.User)
                .WithMany(x => x.RecurringTransactions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.RecurringTransactions)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Account)
                .WithMany()
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Rule>(entity =>
        {
            entity.ToTable("rules");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ConditionJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.ActionJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.Priority).HasDefaultValue(0);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.User)
                .WithMany(x => x.Rules)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccountMember>(entity =>
        {
            entity.ToTable("account_members");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(x => x.InvitedByUserId).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(x => new { x.AccountId, x.UserId }).IsUnique();

            entity.HasOne(x => x.Account)
                .WithMany(x => x.Members)
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany(x => x.AccountMemberships)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccountActivity>(entity =>
        {
            entity.ToTable("account_activities");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(400).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("now()");

            entity.HasOne(x => x.Account)
                .WithMany(x => x.Activities)
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany(x => x.AccountActivities)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static Category[] BuildDefaultCategories()
    {
        return
        [
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f00"), Name = "Food", Type = CategoryType.Expense, Color = "#EF4444", Icon = "utensils", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f01"), Name = "Rent", Type = CategoryType.Expense, Color = "#F97316", Icon = "home", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f02"), Name = "Utilities", Type = CategoryType.Expense, Color = "#EAB308", Icon = "bolt", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f03"), Name = "Transport", Type = CategoryType.Expense, Color = "#22C55E", Icon = "car", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f04"), Name = "Entertainment", Type = CategoryType.Expense, Color = "#06B6D4", Icon = "film", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f05"), Name = "Shopping", Type = CategoryType.Expense, Color = "#3B82F6", Icon = "shopping-bag", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f06"), Name = "Health", Type = CategoryType.Expense, Color = "#6366F1", Icon = "heart", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f07"), Name = "Education", Type = CategoryType.Expense, Color = "#8B5CF6", Icon = "book", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f08"), Name = "Travel", Type = CategoryType.Expense, Color = "#A855F7", Icon = "plane", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f09"), Name = "Subscriptions", Type = CategoryType.Expense, Color = "#D946EF", Icon = "repeat", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f10"), Name = "Miscellaneous", Type = CategoryType.Expense, Color = "#64748B", Icon = "layers", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f11"), Name = "Salary", Type = CategoryType.Income, Color = "#16A34A", Icon = "wallet", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f12"), Name = "Freelance", Type = CategoryType.Income, Color = "#0EA5E9", Icon = "briefcase", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f13"), Name = "Bonus", Type = CategoryType.Income, Color = "#059669", Icon = "gift", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f14"), Name = "Investment", Type = CategoryType.Income, Color = "#22C55E", Icon = "trending-up", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f15"), Name = "Gift", Type = CategoryType.Income, Color = "#14B8A6", Icon = "gift", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f16"), Name = "Refund", Type = CategoryType.Income, Color = "#2DD4BF", Icon = "rotate-ccw", IsArchived = false },
            new Category { Id = Guid.Parse("9b0f5f9a-4ebe-4dd8-8f37-e9f2f68d1f17"), Name = "Other", Type = CategoryType.Income, Color = "#94A3B8", Icon = "circle", IsArchived = false }
        ];
    }
}
