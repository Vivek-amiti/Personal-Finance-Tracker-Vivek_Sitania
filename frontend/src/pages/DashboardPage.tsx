import { useQuery } from "@tanstack/react-query";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { PageHeader } from "../components/PageHeader";
import { SummaryCard } from "../components/SummaryCard";
import { getDashboardSummary } from "../services/dashboardApi";
import { formatCurrency } from "../utils/currency";

export function DashboardPage() {
  const summaryQuery = useQuery({
    queryKey: ["dashboard-summary"],
    queryFn: getDashboardSummary,
  });

  const summary = summaryQuery.data;
  const categoryChartData = (summary?.categorySpend ?? []).map((row, index) => ({
    ...row,
    color: ["#1e4f99", "#2e7bc0", "#159947", "#d99100", "#c3382a", "#6747bc"][index % 6],
  }));
  const budgetUsageData = (summary?.budgetCards ?? []).map((budget) => ({
    category: budget.categoryName,
    usage: Number(budget.usagePercent),
  }));
  const incomeExpenseTrendData = (summary?.incomeExpenseTrend ?? []).map((item) => ({
    period: `${item.month}/${item.year}`,
    income: item.income,
    expense: item.expense,
    net: item.net,
  }));
  const goalProgressData = summary?.goalProgress ?? [];

  return (
    <>
      <PageHeader
        title="Dashboard"
        subtitle="Monthly financial snapshot with spending trends and upcoming obligations."
      />
      {summaryQuery.isLoading ? <p className="page-subtitle">Loading dashboard summary...</p> : null}
      {summaryQuery.isError ? <p className="status-danger">Failed to load dashboard summary.</p> : null}

      <section className="stats-grid">
        <SummaryCard label="Current Balance" value={formatCurrency(summary?.netBalance ?? 0)} />
        <SummaryCard label="Income (Month)" value={formatCurrency(summary?.currentMonthIncome ?? 0)} tone="success" />
        <SummaryCard label="Expenses (Month)" value={formatCurrency(summary?.currentMonthExpense ?? 0)} tone="danger" />
        <SummaryCard
          label="Net (Month)"
          value={formatCurrency((summary?.currentMonthIncome ?? 0) - (summary?.currentMonthExpense ?? 0))}
          tone="warning"
        />
      </section>

      <section className="grid-two">
        <article className="card">
          <h3>Spending by Category</h3>
          {categoryChartData.length === 0 ? (
            <p className="page-subtitle">No expense data for current month.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie data={categoryChartData} dataKey="amount" nameKey="categoryName" outerRadius={90} innerRadius={48}>
                    {categoryChartData.map((item) => (
                      <Cell key={item.categoryName} fill={item.color} />
                    ))}
                  </Pie>
                  <Tooltip formatter={(value: number) => formatCurrency(Number(value))} />
                  <Legend />
                </PieChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>
        <article className="card">
          <h3>Budget Progress</h3>
          {budgetUsageData.length === 0 ? (
            <p className="page-subtitle">No budgets configured for current month.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={budgetUsageData}>
                  <XAxis dataKey="category" hide />
                  <YAxis />
                  <Tooltip formatter={(value: number) => `${Number(value).toFixed(1)}%`} />
                  <Bar dataKey="usage" fill="#1e4f99" radius={[8, 8, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>
      </section>

      <section className="grid-two" style={{ marginTop: 14 }}>
        <article className="card">
          <h3>Income vs Expense Trend</h3>
          {incomeExpenseTrendData.length === 0 ? (
            <p className="page-subtitle">No trend data available.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={incomeExpenseTrendData}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="period" />
                  <YAxis />
                  <Tooltip formatter={(value: number) => formatCurrency(Number(value))} />
                  <Legend />
                  <Line type="monotone" dataKey="income" stroke="#159947" strokeWidth={2} />
                  <Line type="monotone" dataKey="expense" stroke="#c3382a" strokeWidth={2} />
                  <Line type="monotone" dataKey="net" stroke="#1e4f99" strokeWidth={2} />
                </LineChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>
        <article className="card">
          <h3>Savings Goal Progress</h3>
          {goalProgressData.length === 0 ? (
            <p className="page-subtitle">No savings goals created yet.</p>
          ) : (
            <ul>
              {goalProgressData.map((goal) => (
                <li key={goal.goalId}>
                  {goal.goalName}: {formatCurrency(goal.currentAmount)} / {formatCurrency(goal.targetAmount)} ({goal.progressPercent}
                  %)
                </li>
              ))}
            </ul>
          )}
        </article>
      </section>

      <section className="grid-two" style={{ marginTop: 14 }}>
        <article className="card">
          <h3>Recent Transactions</h3>
          <ul>
            {(summary?.recentTransactions ?? []).map((transaction) => {
              const signedAmount = transaction.type === "Expense" ? -transaction.amount : transaction.amount;
              return (
                <li key={transaction.id}>
                  {transaction.merchantOrNote} ({transaction.accountName}) {formatCurrency(signedAmount)}
                </li>
              );
            })}
          </ul>
        </article>
        <article className="card">
          <h3>Upcoming Recurring Payments</h3>
          <ul>
            {(summary?.upcomingRecurring ?? []).map((item) => (
              <li key={item.id}>
                {item.title} - {item.nextRunDate} ({formatCurrency(item.amount)})
              </li>
            ))}
          </ul>
        </article>
      </section>
    </>
  );
}
