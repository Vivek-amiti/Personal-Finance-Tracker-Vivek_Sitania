using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.Entities;

namespace PersonalFinanceTracker.Api.Services;

public class RecurringTransactionWorker(IServiceScopeFactory scopeFactory, ILogger<RecurringTransactionWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RunCycleOnceAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunCycleOnceAsync(stoppingToken);
        }
    }

    public async Task RunCycleOnceAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var rulesEngine = scope.ServiceProvider.GetRequiredService<IRulesEngineService>();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var now = DateTime.UtcNow;

            var recurringItems = await context.RecurringTransactions
                .Where(x =>
                    x.AutoCreateTransaction &&
                    !x.IsPaused &&
                    x.NextRunDate <= today &&
                    (x.EndDate == null || x.NextRunDate <= x.EndDate))
                .ToListAsync(cancellationToken);

            if (recurringItems.Count == 0)
            {
                return;
            }

            foreach (var recurring in recurringItems)
            {
                if (recurring.AccountId is null || recurring.Type == TransactionType.Transfer)
                {
                    AdvanceNextRun(recurring, today);
                    continue;
                }

                var account = await context.Accounts.FirstOrDefaultAsync(
                    x => x.Id == recurring.AccountId.Value && x.UserId == recurring.UserId,
                    cancellationToken);

                if (account is null)
                {
                    AdvanceNextRun(recurring, today);
                    continue;
                }

                while (IsDueOnOrBeforeToday(recurring, today))
                {
                    var transactionDate = recurring.NextRunDate;
                    var transaction = new FinanceTransaction
                    {
                        UserId = recurring.UserId,
                        AccountId = recurring.AccountId.Value,
                        Type = recurring.Type,
                        Amount = recurring.Amount,
                        TransactionDate = transactionDate,
                        CategoryId = recurring.CategoryId,
                        Merchant = recurring.Title,
                        Note = $"Auto-generated from recurring item: {recurring.Title}",
                        PaymentMethod = "Auto",
                        RecurringTransactionId = recurring.Id,
                        CreatedAt = now,
                        UpdatedAt = now
                    };

                    await rulesEngine.ApplyRulesAsync(recurring.UserId, transaction, cancellationToken);

                    if (recurring.Type == TransactionType.Income)
                    {
                        account.CurrentBalance += recurring.Amount;
                    }
                    else if (recurring.Type == TransactionType.Expense)
                    {
                        account.CurrentBalance -= recurring.Amount;
                    }

                    account.LastUpdatedAt = now;
                    context.Transactions.Add(transaction);
                    recurring.NextRunDate = IncrementDate(transactionDate, recurring.Frequency);
                }

                if (recurring.EndDate.HasValue && recurring.NextRunDate > recurring.EndDate.Value)
                {
                    recurring.IsPaused = true;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Recurring transaction worker failed.");
        }
    }

    private static bool IsDueOnOrBeforeToday(RecurringTransaction recurring, DateOnly today)
    {
        if (recurring.NextRunDate > today)
        {
            return false;
        }

        if (!recurring.EndDate.HasValue)
        {
            return true;
        }

        return recurring.NextRunDate <= recurring.EndDate.Value;
    }

    private static void AdvanceNextRun(RecurringTransaction recurring, DateOnly today)
    {
        while (IsDueOnOrBeforeToday(recurring, today))
        {
            recurring.NextRunDate = IncrementDate(recurring.NextRunDate, recurring.Frequency);
        }

        if (recurring.EndDate.HasValue && recurring.NextRunDate > recurring.EndDate.Value)
        {
            recurring.IsPaused = true;
        }
    }

    private static DateOnly IncrementDate(DateOnly date, RecurringFrequency frequency)
    {
        return frequency switch
        {
            RecurringFrequency.Daily => date.AddDays(1),
            RecurringFrequency.Weekly => date.AddDays(7),
            RecurringFrequency.Monthly => date.AddMonths(1),
            RecurringFrequency.Yearly => date.AddYears(1),
            _ => date.AddMonths(1)
        };
    }
}
