using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;
using Xunit;

namespace PersonalFinanceTracker.Api.Tests;

public class RecurringTransactionWorkerTests
{
    [Fact]
    public async Task RunCycleOnceAsync_CreatesTransactionsAndAdvancesNextRunDate_WhenItemIsDue()
    {
        var services = new ServiceCollection();
        var dbRoot = new InMemoryDatabaseRoot();
        var dbName = Guid.NewGuid().ToString("N");
        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase(dbName, dbRoot));
        services.AddLogging();

        using var provider = services.BuildServiceProvider();
        var userId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var recurringId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            context.Users.Add(new User
            {
                Id = userId,
                Email = $"worker_test_{Guid.NewGuid():N}@example.com",
                PasswordHash = "test_hash"
            });

            context.Accounts.Add(new Account
            {
                Id = accountId,
                UserId = userId,
                Name = "Worker Account",
                Type = AccountType.BankAccount,
                OpeningBalance = 1000,
                CurrentBalance = 1000
            });

            context.RecurringTransactions.Add(new RecurringTransaction
            {
                Id = recurringId,
                UserId = userId,
                Title = "Daily Subscription",
                Type = TransactionType.Expense,
                Amount = 100,
                Frequency = RecurringFrequency.Daily,
                StartDate = today.AddDays(-1),
                NextRunDate = today.AddDays(-1),
                AutoCreateTransaction = true,
                IsPaused = false,
                AccountId = accountId
            });

            await context.SaveChangesAsync();
        }

        var worker = new RecurringTransactionWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<RecurringTransactionWorker>.Instance);

        await worker.RunCycleOnceAsync();

        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var recurring = await context.RecurringTransactions.FirstAsync(x => x.Id == recurringId);
            var account = await context.Accounts.FirstAsync(x => x.Id == accountId);
            var generated = await context.Transactions
                .Where(x => x.RecurringTransactionId == recurringId)
                .ToListAsync();

            Assert.Equal(2, generated.Count);
            Assert.Equal(today.AddDays(1), recurring.NextRunDate);
            Assert.Equal(800, account.CurrentBalance);
        }

        await worker.RunCycleOnceAsync();

        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var generatedCount = await context.Transactions.CountAsync(x => x.RecurringTransactionId == recurringId);
            Assert.Equal(2, generatedCount);
        }
    }
}
