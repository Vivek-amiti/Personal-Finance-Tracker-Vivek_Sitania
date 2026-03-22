const recurringItems = [
  { title: "Netflix", amount: 499, frequency: "Monthly", nextRun: "2026-03-20" },
  { title: "Rent", amount: 25000, frequency: "Monthly", nextRun: "2026-03-25" },
  { title: "Spotify", amount: 119, frequency: "Monthly", nextRun: "2026-03-27" },
];

export function RecurringList() {
  return (
    <div className="card">
      <table className="table">
        <thead>
          <tr>
            <th>Title</th>
            <th>Amount</th>
            <th>Frequency</th>
            <th>Next Run</th>
          </tr>
        </thead>
        <tbody>
          {recurringItems.map((item) => (
            <tr key={item.title}>
              <td>{item.title}</td>
              <td>{item.amount.toLocaleString()}</td>
              <td>{item.frequency}</td>
              <td>{item.nextRun}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
