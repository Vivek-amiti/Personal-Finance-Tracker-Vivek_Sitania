import { useState } from "react";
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
  getIncomeVsExpenseReport,
  getSavingsProgressReport,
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

  const accountsQuery = useQuery({
    queryKey: ["accounts"],
    queryFn: getAccounts,
  });

  const categoriesQuery = useQuery({
    queryKey: ["categories"],
    queryFn: getCategories,
  });

  const categorySpendQuery = useQuery({
    queryKey: ["report-category-spend", fromDate, toDate, accountId, categoryId, type],
    queryFn: () =>
      getCategorySpendReport({
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
        accountId: accountId || undefined,
        categoryId: categoryId || undefined,
        type: type || undefined,
      }),
  });

  const incomeExpenseQuery = useQuery({
    queryKey: ["report-income-expense", fromDate, toDate, type],
    queryFn: () =>
      getIncomeVsExpenseReport({
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
        type: type || undefined,
      }),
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
      const blob = await downloadTransactionsCsv({
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
        type: type || undefined,
        accountId: accountId || undefined,
        categoryId: categoryId || undefined,
      });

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

  const categoryChartData = (categorySpendQuery.data ?? []).map((item) => ({
    category: item.categoryName,
    amount: item.totalAmount,
  }));

  const incomeExpenseChartData = (incomeExpenseQuery.data ?? []).map((item) => ({
    period: `${item.month}/${item.year}`,
    income: item.income,
    expense: item.expense,
    net: item.net,
  }));

  return (
    <>
      <PageHeader title="Reports" subtitle="Filter, analyze, and export spend and balance trends." />

      <article className="card" style={{ marginBottom: 14 }}>
        <div style={{ display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(160px, 1fr))" }}>
          <input
            className="search-input"
            type="date"
            value={fromDate}
            onChange={(event) => setFromDate(event.target.value)}
          />
          <input
            className="search-input"
            type="date"
            value={toDate}
            onChange={(event) => setToDate(event.target.value)}
          />
          <select className="search-input" value={accountId} onChange={(event) => setAccountId(event.target.value)}>
            <option value="">All Accounts</option>
            {(accountsQuery.data ?? []).map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
          <select className="search-input" value={categoryId} onChange={(event) => setCategoryId(event.target.value)}>
            <option value="">All Categories</option>
            {(categoriesQuery.data ?? []).map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
          <select className="search-input" value={type} onChange={(event) => setType(event.target.value as "" | TransactionKind)}>
            <option value="">All Types</option>
            <option value="Income">Income</option>
            <option value="Expense">Expense</option>
            <option value="Transfer">Transfer</option>
          </select>
          <button type="button" className="primary-btn" onClick={exportCsv} disabled={Boolean(dateValidationError)}>
            Export CSV
          </button>
        </div>
        {dateValidationError ? <p className="validation-error">{dateValidationError}</p> : null}
      </article>

      <section className="grid-two">
        <article className="card">
          <h3>Category Spend</h3>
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
          <h3>Income vs Expense</h3>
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

      <article className="card table-wrap" style={{ marginTop: 14 }}>
        <h3>Account Balance Trend</h3>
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

      <article className="card table-wrap" style={{ marginTop: 14 }}>
        <h3>Savings Progress</h3>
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
