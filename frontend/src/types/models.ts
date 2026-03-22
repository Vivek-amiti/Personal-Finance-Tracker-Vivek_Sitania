export type TransactionKind = "Income" | "Expense" | "Transfer";
export type AccountType = "BankAccount" | "CreditCard" | "CashWallet" | "SavingsAccount";
export type CategoryType = "Income" | "Expense";
export type RecurringFrequency = "Daily" | "Weekly" | "Monthly" | "Yearly";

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
