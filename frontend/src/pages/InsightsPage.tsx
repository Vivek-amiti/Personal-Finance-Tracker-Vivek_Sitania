import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { PageHeader } from "../components/PageHeader";
import { getHealthScore, getInsights } from "../services/insightsApi";
import { getNetWorthReport, getTrendsReport } from "../services/reportsApi";
import { formatCurrency } from "../utils/currency";

export function InsightsPage() {
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");

  const healthQuery = useQuery({
    queryKey: ["insights-health-score"],
    queryFn: getHealthScore,
  });

  const insightsQuery = useQuery({
    queryKey: ["insights-feed"],
    queryFn: getInsights,
  });

  const trendsQuery = useQuery({
    queryKey: ["insights-trends", fromDate, toDate],
    queryFn: () =>
      getTrendsReport({
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
      }),
  });

  const netWorthQuery = useQuery({
    queryKey: ["insights-net-worth", fromDate, toDate],
    queryFn: () =>
      getNetWorthReport({
        fromDate: fromDate || undefined,
        toDate: toDate || undefined,
      }),
  });

  const health = healthQuery.data;

  const savingsRateChart = useMemo(
    () =>
      (trendsQuery.data?.savingsRateTrend ?? []).map((item) => ({
        period: `${item.month}/${item.year}`,
        savingsRate: item.savingsRate,
      })),
    [trendsQuery.data?.savingsRateTrend],
  );

  const netWorthChart = useMemo(
    () =>
      (netWorthQuery.data ?? []).map((item) => ({
        period: `${item.month}/${item.year}`,
        netWorth: item.netWorth,
      })),
    [netWorthQuery.data],
  );

  return (
    <>
      <PageHeader
        title="Insights"
        subtitle="Financial health scoring, deep insights, and trend diagnostics."
      />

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
        </div>
      </article>

      <section className="stats-grid">
        <article className="card score-card">
          <p className="stat-label">Financial Health Score</p>
          <h2 className="score-value">{Math.round(health?.score ?? 0)}</h2>
          <p className="page-subtitle">0 to 100 based on savings, stability, budgets, and cash buffer.</p>
        </article>
        <article className="card">
          <p className="stat-label">Savings Rate</p>
          <h3 className="stat-value">{Math.round(health?.breakdown.savingsRateScore ?? 0)}</h3>
        </article>
        <article className="card">
          <p className="stat-label">Expense Stability</p>
          <h3 className="stat-value">{Math.round(health?.breakdown.expenseStabilityScore ?? 0)}</h3>
        </article>
        <article className="card">
          <p className="stat-label">Budget Adherence</p>
          <h3 className="stat-value">{Math.round(health?.breakdown.budgetAdherenceScore ?? 0)}</h3>
        </article>
        <article className="card">
          <p className="stat-label">Cash Buffer</p>
          <h3 className="stat-value">{Math.round(health?.breakdown.cashBufferScore ?? 0)}</h3>
        </article>
      </section>

      <section className="grid-two">
        <article className="card">
          <h3 style={{ marginTop: 0 }}>Savings Rate Trend</h3>
          {savingsRateChart.length === 0 ? (
            <p className="page-subtitle">No savings trend data.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={savingsRateChart}>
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
          <h3 style={{ marginTop: 0 }}>Net Worth Trend</h3>
          {netWorthChart.length === 0 ? (
            <p className="page-subtitle">No net worth trend data.</p>
          ) : (
            <div className="chart-panel">
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={netWorthChart}>
                  <CartesianGrid strokeDasharray="3 3" />
                  <XAxis dataKey="period" />
                  <YAxis />
                  <Tooltip formatter={(value: number) => formatCurrency(Number(value))} />
                  <Line dataKey="netWorth" stroke="#1e4f99" strokeWidth={3} dot={false} />
                </LineChart>
              </ResponsiveContainer>
            </div>
          )}
        </article>
      </section>

      <section className="grid-two" style={{ marginTop: 16 }}>
        <article className="card">
          <h3 style={{ marginTop: 0 }}>Key Insights</h3>
          {insightsQuery.isLoading ? <p className="page-subtitle">Loading insights...</p> : null}
          {insightsQuery.isError ? <p className="status-danger">Failed to load insights.</p> : null}
          <div className="insight-list">
            {(insightsQuery.data ?? []).map((item) => (
              <div key={`${item.type}-${item.title}`} className={`insight-item insight-${item.severity.toLowerCase()}`}>
                <h4>{item.title}</h4>
                <p>{item.message}</p>
              </div>
            ))}
            {(insightsQuery.data ?? []).length === 0 ? <p className="page-subtitle">No insights available yet.</p> : null}
          </div>
        </article>
        <article className="card">
          <h3 style={{ marginTop: 0 }}>Suggestions</h3>
          <ul className="suggestion-list">
            {(health?.suggestions ?? []).map((suggestion) => (
              <li key={suggestion}>{suggestion}</li>
            ))}
            {(health?.suggestions ?? []).length === 0 ? <li>Suggestions will appear after enough financial activity.</li> : null}
          </ul>
        </article>
      </section>
    </>
  );
}
