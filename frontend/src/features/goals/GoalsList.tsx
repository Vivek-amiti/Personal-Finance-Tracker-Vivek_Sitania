const goals = [
  { name: "Emergency Fund", current: 45000, target: 100000, due: "Dec 2026" },
  { name: "Vacation", current: 20000, target: 50000, due: "Aug 2026" },
];

export function GoalsList() {
  return (
    <div className="card">
      <table className="table">
        <thead>
          <tr>
            <th>Goal</th>
            <th>Progress</th>
            <th>Target</th>
            <th>Due</th>
          </tr>
        </thead>
        <tbody>
          {goals.map((goal) => {
            const percent = Math.round((goal.current / goal.target) * 100);
            return (
              <tr key={goal.name}>
                <td>{goal.name}</td>
                <td style={{ width: "45%" }}>
                  <div className="progress">
                    <div className="progress-fill" style={{ width: `${percent}%` }} />
                  </div>
                </td>
                <td>
                  {goal.current.toLocaleString()} / {goal.target.toLocaleString()} ({percent}%)
                </td>
                <td>{goal.due}</td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
