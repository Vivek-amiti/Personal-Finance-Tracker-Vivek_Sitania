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

public enum AccountMemberRole
{
    Owner,
    Editor,
    Viewer
}

public enum RuleField
{
    Merchant,
    Amount,
    Category,
    Type,
    Note
}

public enum RuleOperator
{
    Equals,
    Contains,
    StartsWith,
    EndsWith,
    GreaterThan,
    LessThan
}

public enum RuleActionType
{
    SetCategory,
    AddTag,
    TriggerAlert
}
