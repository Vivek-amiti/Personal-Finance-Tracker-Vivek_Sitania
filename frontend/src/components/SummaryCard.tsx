type SummaryCardProps = {
  label: string;
  value: string;
  tone?: "success" | "warning" | "danger";
};

export function SummaryCard({ label, value, tone }: SummaryCardProps) {
  const toneClass =
    tone === "success"
      ? "status-success"
      : tone === "warning"
        ? "status-warning"
        : tone === "danger"
          ? "status-danger"
          : "";

  return (
    <article className="card">
      <div className="stat-label">{label}</div>
      <h3 className={`stat-value ${toneClass}`}>{value}</h3>
    </article>
  );
}
