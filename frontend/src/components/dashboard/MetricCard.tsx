import Icon from "../Icon";

export default function MetricCard({
  label,
  value,
  change,
  note,
  icon,
  tone,
}: {
  label: string;
  value: string;
  change: string;
  note: string;
  icon: "chart" | "credit" | "receipt" | "package";
  tone: string;
}) {
  const alert = label === "Low stock products";
  return (
    <article className="metric-card-v2">
      <div className="metric-card-top">
        <span>{label}</span>
        <span className={`metric-symbol ${tone}`}>
          <Icon name={icon} size={18} />
        </span>
      </div>
      <strong>{value}</strong>
      <div className="metric-comparison">
        <span className={alert ? "metric-alert" : "metric-change"}>
          {!alert && /^[+-]/.test(change) && <Icon name="trend" size={13} />}
          {change}
        </span>
        <span>{note}</span>
      </div>
    </article>
  );
}
