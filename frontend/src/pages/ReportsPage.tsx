import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { PageHeader } from "../components/PageHeader";
import {
  downloadTransactionsCsv,
  getAccountBalanceTrendReport,
  getCategorySpendReport,
  getNetWorthReport,
  getSavingsProgressReport,
  getTrendsReport,
} from "../services/reportsApi";
import { getAccounts } from "../services/accountsApi";
import { getCategories } from "../services/categoriesApi";
import { useToast } from "../hooks/useToast";
import { formatCurrency } from "../utils/currency";
import type { TransactionKind } from "../types/models";

export function ReportsPage() {
  const { addToast } = useToast();
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [accountId, setAccountId] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [type, setType] = useState<"" | TransactionKind>("");
  const dateValidationError =
    fromDate && toDate && fromDate > toDate ? "From date cannot be after To date." : null;

  const queryParams = {
    fromDate: fromDate || undefined,
    toDate: toDate || undefined,
    accountId: accountId || undefined,
    categoryId: categoryId || undefined,
    type: type || undefined,
  };

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  const categoriesQuery = useQuery({
    queryKey: ["categories"],
    queryFn: getCategories,
  });

  const categorySpendQuery = useQuery({
    queryKey: ["report-category-spend", queryParams],
    queryFn: () => getCategorySpendReport(queryParams),
  });

  const trendsQuery = useQuery({
    queryKey: ["report-trends", queryParams],
    queryFn: () => getTrendsReport(queryParams),
  });

  const netWorthQuery = useQuery({
    queryKey: ["report-net-worth", fromDate, toDate],
    queryFn: () => getNetWorthReport({ fromDate: fromDate || undefined, toDate: toDate || undefined }),
  });

  const accountTrendQuery = useQuery({
    queryKey: ["report-account-trend"],
    queryFn: getAccountBalanceTrendReport,
  });

  const savingsProgressQuery = useQuery({
    queryKey: ["report-savings-progress"],
    queryFn: getSavingsProgressReport,
  });

  async function exportCsv() {
    try {
      const blob = await downloadTransactionsCsv(queryParams);
      const url = window.URL.createObjectURL(blob);
      const anchor = document.createElement("a");
      anchor.href = url;
      anchor.download = `transactions_${new Date().toISOString().slice(0, 19).replaceAll(":", "-")}.csv`;
      anchor.click();
      window.URL.revokeObjectURL(url);
      addToast({
        type: "success",
        title: "CSV Exported",
        message: "Filtered transactions report downloaded.",
      });
    } catch {
      addToast({
        type: "error",
        title: "Export Failed",
        message: "Could not export transactions CSV.",
      });
    }
  }

  const categoryChartData = useMemo(
    () =>
      (categorySpendQuery.data ?? []).map((item) => ({
        category: item.categoryName,
        amount: item.totalAmount,
      })),
    [categorySpendQuery.data],
  );

  const incomeExpenseChartData = useMemo(
    () =>
      (trendsQuery.data?.incomeExpenseTrend ?? []).map((item) => ({
        period: `${item.month}/${item.year}`,
        income: item.income,
        expense: item.expense,
        net: item.net,
      })),
    [trendsQuery.data?.incomeExpenseTrend],
  );

  const savingsRateChartData = useMemo(
    () =>
      (trendsQuery.data?.savingsRateTrend ?? []).map((item) => ({
        period: `${item.month}/${item.year}`,
        savingsRate: item.savingsRate,
      })),
    [trendsQuery.data?.savingsRateTrend],
  );

  const netWorthChartData = useMemo(
    () =>
      (netWorthQuery.data ?? []).map((point) => ({
        period: `${point.month}/${point.year}`,
        netWorth: point.netWorth,
      })),
    [netWorthQuery.data],
  );

  const topCategoryTrend = trendsQuery.data?.categoryTrends?.[0];
  const topCategoryTrendData = useMemo(
    () =>
      (topCategoryTrend?.points ?? []).map((point) => ({
        period: `${point.month}/${point.year}`,
        amount: point.amount,
      })),
    [topCategoryTrend?.points],
  );

  return (
    <>
      <PageHeader title="Reports" subtitle="Deep analysis across spend patterns, savings trend, and net worth." />

      <article className="card" style={{ marginBottom: 16 }}>
        <div className="form-grid">
          <label className="field">
            <span>From Date</span>
            <input type="date" value={fromDate} onChange={(event) => setFromDate(event.target.value)} />
          </label>
          <label className="field">
            <span>To Date</span>
            <input type="date" value={toDate} onChange={(event) => setToDate(event.target.value)} />
          </label>
          <label className="field">
            <span>Account</span>
            <select value={accountId} onChange={(event) => setAccountId(event.target.value)}>
              <option value="">All Accounts</option>
              {(accountsQuery.data ?? []).map((account) => (
                <option key={account.id} value={account.id}>
                  {account.name}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Category</span>
            <select value={categoryId} onChange={(event) => setCategoryId(event.target.value)}>
              <option value="">All Categories</option>
              {(categoriesQuery.data ?? []).map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Type</span>
            <select value={type} onChange={(event) => setType(event.target.value as "" | TransactionKind)}>
              <option value="">All Types</option>
              <option value="Income">Income</option>
              <option value="Expense">Expense</option>
              <option value="Transfer">Transfer</option>
            </select>
          </label>
          <div className="button-row">
            <button type="button" className="primary-btn" onClick={exportCsv} disabled={Boolean(dateValidationError)}>
              Export CSV
            </button>
          </div>
        </div>
        {dateValidationError ? <p className="validation-error">{dateValidationError}</p> : null}
      </article>

      <section className="grid-two">
        <article className="card">
          <h3 style={{ marginTop: 0 }}>Category Spend</h3>
          {categoryChartData.length === 0 ? (
            <p className="page-subtitle">No category spend data for selected range.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={categoryChartData}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="category" hide />
                  <YAxis />
                  <Tooltip formatter={(value: number) => formatCurrency(Number(value))} />
                  <Bar dataKey="amount" fill="#1e4f99" radius={[8, 8, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>

        <article className="card">
          <h3 style={{ marginTop: 0 }}>Income vs Expense</h3>
          {incomeExpenseChartData.length === 0 ? (
            <p className="page-subtitle">No trend data for selected range.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={incomeExpenseChartData}>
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
      </section>

      <section className="grid-two" style={{ marginTop: 16 }}>
        <article className="card">
          <h3 style={{ marginTop: 0 }}>Savings Rate Trend</h3>
          {savingsRateChartData.length === 0 ? (
            <p className="page-subtitle">No savings rate trend for selected range.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={savingsRateChartData}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="period" />
                  <YAxis />
                  <Tooltip formatter={(value: number) => `${value}%`} />
                  <Bar dataKey="savingsRate" fill="#00b894" radius={[8, 8, 0, 0]} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>

        <article className="card">
          <h3 style={{ marginTop: 0 }}>Net Worth</h3>
          {netWorthChartData.length === 0 ? (
            <p className="page-subtitle">No net worth data available.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={netWorthChartData}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="period" />
                  <YAxis />
                  <Tooltip formatter={(value: number) => formatCurrency(Number(value))} />
                  <Line type="monotone" dataKey="netWorth" stroke="#11698e" strokeWidth={3} dot={false} />
                </LineChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>
      </section>

      <section className="grid-two" style={{ marginTop: 16 }}>
        <article className="card">
          <h3 style={{ marginTop: 0 }}>Top Category Trend ({topCategoryTrend?.categoryName ?? "N/A"})</h3>
          {topCategoryTrendData.length === 0 ? (
            <p className="page-subtitle">No category trend data available.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={topCategoryTrendData}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="period" />
                  <YAxis />
                  <Tooltip formatter={(value: number) => formatCurrency(Number(value))} />
                  <Line type="monotone" dataKey="amount" stroke="#ff8e3c" strokeWidth={3} />
                </LineChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>

        <article className="card table-wrap">
          <h3 style={{ marginTop: 0 }}>Account Balance Snapshot</h3>
          <table className="table">
            <thead>
              <tr>
                <th>Account</th>
                <th>Balance</th>
                <th>As Of</th>
              </tr>
            </thead>
            <tbody>
              {(accountTrendQuery.data ?? []).map((item) => (
                <tr key={item.accountId}>
                  <td>{item.accountName}</td>
                  <td>{formatCurrency(item.balance)}</td>
                  <td>{item.asOfDate}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </article>
      </section>

      <article className="card table-wrap" style={{ marginTop: 16 }}>
        <h3 style={{ marginTop: 0 }}>Savings Progress Report</h3>
        {(savingsProgressQuery.data ?? []).length === 0 ? (
          <p className="page-subtitle">No savings goals found.</p>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>Goal</th>
                <th>Current</th>
                <th>Target</th>
                <th>Progress</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {(savingsProgressQuery.data ?? []).map((goal) => (
                <tr key={goal.goalId}>
                  <td>{goal.goalName}</td>
                  <td>{formatCurrency(goal.currentAmount)}</td>
                  <td>{formatCurrency(goal.targetAmount)}</td>
                  <td>{goal.progressPercent}%</td>
                  <td>{goal.status}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </article>
    </>
  );
}
