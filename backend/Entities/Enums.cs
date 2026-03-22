namespace PersonalFinanceTracker.Api.Entities;

public enum TransactionType
{
    Income,
    Expense,
    Transfer
}

public enum CategoryType
{
    Income,
    Expense
}

public enum AccountType
{
    BankAccount,
    CreditCard,
    CashWallet,
    SavingsAccount
}

public enum GoalStatus
{
    Active,
    Completed,
    Paused
}

public enum RecurringFrequency
{
    Daily,
    Weekly,
    Monthly,
    Yearly
}
