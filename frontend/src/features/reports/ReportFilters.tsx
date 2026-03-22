export function ReportFilters() {
  return (
    <div className="card" style={{ marginBottom: 14 }}>
      <div style={{ display: "flex", gap: 10, flexWrap: "wrap" }}>
        <select className="search-input" style={{ maxWidth: 180 }}>
          <option>This Month</option>
          <option>Last 3 Months</option>
          <option>This Year</option>
        </select>
        <select className="search-input" style={{ maxWidth: 140 }}>
          <option>All Accounts</option>
        </select>
        <select className="search-input" style={{ maxWidth: 120 }}>
          <option>All Types</option>
          <option>Expense</option>
          <option>Income</option>
        </select>
      </div>
    </div>
  );
}
