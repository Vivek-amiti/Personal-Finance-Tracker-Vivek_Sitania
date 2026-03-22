const budgetItems = [
  { category: "Food", spent: 650, total: 800 },
  { category: "Transport", spent: 120, total: 250 },
  { category: "Entertainment", spent: 210, total: 200 },
  { category: "Shopping", spent: 75, total: 300 },
];

export function BudgetProgressList() {
  return (
    <div className="card">
      <table className="table">
        <thead>
          <tr>
            <th>Category</th>
            <th>Progress</th>
            <th>Usage</th>
          </tr>
        </thead>
        <tbody>
          {budgetItems.map((item) => {
            const percent = Math.round((item.spent / item.total) * 100);
            return (
              <tr key={item.category}>
                <td>{item.category}</td>
                <td style={{ width: "55%" }}>
                  <div className="progress">
                    <div className="progress-fill" style={{ width: `${Math.min(percent, 100)}%` }} />
                  </div>
                </td>
                <td className={percent > 100 ? "status-danger" : percent >= 80 ? "status-warning" : ""}>
                  {item.spent} / {item.total} ({percent}%)
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
