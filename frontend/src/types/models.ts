export type TransactionKind = "Income" | "Expense" | "Transfer";
export type AccountType = "BankAccount" | "CreditCard" | "CashWallet" | "SavingsAccount";
export type CategoryType = "Income" | "Expense";
export type RecurringFrequency = "Daily" | "Weekly" | "Monthly" | "Yearly";
export type AccountMemberRole = "Owner" | "Editor" | "Viewer";
export type RuleField = "Merchant" | "Amount" | "Category" | "Type" | "Note";
export type RuleOperator = "Equals" | "Contains" | "StartsWith" | "EndsWith" | "GreaterThan" | "LessThan";
export type RuleActionType = "SetCategory" | "AddTag" | "TriggerAlert";

export type AuthResponse = {
  accessToken: string;
  refreshToken: string;
  expiresAtUtc: string;
  user: {
    id: string;
    email: string;
    displayName?: string | null;
  };
};

export type Account = {
  id: string;
  name: string;
  type: AccountType;
  openingBalance: number;
  currentBalance: number;
  institutionName?: string | null;
  createdAt: string;
  lastUpdatedAt: string;
  currentUserRole?: AccountMemberRole;
};

export type AccountMember = {
  userId: string;
  email: string;
  displayName?: string | null;
  role: AccountMemberRole;
  isOwner: boolean;
};

export type Category = {
  id: string;
  userId?: string | null;
  name: string;
  type: CategoryType;
  color?: string | null;
  icon?: string | null;
  isArchived: boolean;
};

export type FinanceTransaction = {
  id: string;
  type: TransactionKind;
  amount: number;
  date: string;
  accountId: string;
  accountName?: string | null;
  destinationAccountId?: string | null;
  destinationAccountName?: string | null;
  categoryId?: string | null;
  categoryName?: string | null;
  merchant?: string | null;
  note?: string | null;
  paymentMethod?: string | null;
  tags: string[];
  createdAt: string;
  updatedAt: string;
};

export type TransactionListResponse = {
  items: FinanceTransaction[];
  totalCount: number;
  page: number;
  pageSize: number;
};

export type DashboardSummary = {
  currentMonthIncome: number;
  currentMonthExpense: number;
  netBalance: number;
  budgetCards: Array<{
    budgetId: string;
    categoryId: string;
    categoryName: string;
    budgetAmount: number;
    spentAmount: number;
    usagePercent: number;
  }>;
  categorySpend: Array<{
    categoryId?: string | null;
    categoryName: string;
    amount: number;
  }>;
  incomeExpenseTrend: Array<{
    year: number;
    month: number;
    income: number;
    expense: number;
    net: number;
  }>;
  goalProgress: Array<{
    goalId: string;
    goalName: string;
    targetAmount: number;
    currentAmount: number;
    progressPercent: number;
    status: GoalStatus;
  }>;
  recentTransactions: Array<{
    id: string;
    date: string;
    merchantOrNote: string;
    type: TransactionKind;
    amount: number;
    accountName: string;
    categoryName?: string | null;
  }>;
  upcomingRecurring: Array<{
    id: string;
    title: string;
    amount: number;
    nextRunDate: string;
    frequency: RecurringFrequency;
  }>;
};

export type Budget = {
  id: string;
  categoryId: string;
  categoryName: string;
  month: number;
  year: number;
  amount: number;
  alertThresholdPercent: number;
  spentAmount: number;
  usagePercent: number;
};

export type GoalStatus = "Active" | "Completed" | "Paused";

export type Goal = {
  id: string;
  name: string;
  targetAmount: number;
  currentAmount: number;
  targetDate?: string | null;
  linkedAccountId?: string | null;
  linkedAccountName?: string | null;
  icon?: string | null;
  color?: string | null;
  status: GoalStatus;
  progressPercent: number;
};

export type RecurringTransaction = {
  id: string;
  title: string;
  type: TransactionKind;
  amount: number;
  categoryId?: string | null;
  categoryName?: string | null;
  accountId?: string | null;
  accountName?: string | null;
  frequency: RecurringFrequency;
  startDate: string;
  endDate?: string | null;
  nextRunDate: string;
  autoCreateTransaction: boolean;
  isPaused: boolean;
};

export type CategorySpendItem = {
  categoryId?: string | null;
  categoryName: string;
  totalAmount: number;
};

export type IncomeExpenseTrendItem = {
  year: number;
  month: number;
  income: number;
  expense: number;
  net: number;
};

export type AccountBalanceTrendItem = {
  accountId: string;
  accountName: string;
  balance: number;
  asOfDate: string;
};

export type SavingsProgressItem = {
  goalId: string;
  goalName: string;
  targetAmount: number;
  currentAmount: number;
  progressPercent: number;
  status: GoalStatus;
  targetDate?: string | null;
};

export type ForecastMonth = {
  currentBalance: number;
  forecastedEndOfMonthBalance: number;
  safeToSpend: number;
  expectedRecurringIncome: number;
  expectedRecurringExpense: number;
  negativeBalanceLikely: boolean;
  warning?: string | null;
};

export type ForecastDailyPoint = {
  date: string;
  projectedBalance: number;
};

export type HealthScoreBreakdown = {
  savingsRateScore: number;
  expenseStabilityScore: number;
  budgetAdherenceScore: number;
  cashBufferScore: number;
};

export type HealthScore = {
  score: number;
  breakdown: HealthScoreBreakdown;
  suggestions: string[];
};

export type InsightItem = {
  type: string;
  title: string;
  message: string;
  severity: string;
};

export type RuleCondition = {
  field: RuleField;
  operator: RuleOperator;
  value: string;
};

export type RuleAction = {
  type: RuleActionType;
  value: string;
};

export type Rule = {
  id: string;
  name: string;
  condition: RuleCondition;
  action: RuleAction;
  isActive: boolean;
  priority: number;
  createdAt: string;
  updatedAt: string;
};

export type TrendsReport = {
  incomeExpenseTrend: IncomeExpenseTrendItem[];
  savingsRateTrend: Array<{
    year: number;
    month: number;
    savingsRate: number;
  }>;
  categoryTrends: Array<{
    categoryName: string;
    points: Array<{
      year: number;
      month: number;
      amount: number;
    }>;
  }>;
};

export type NetWorthPoint = {
  year: number;
  month: number;
  netWorth: number;
};
