import Icon from "../Icon";

export type RevenuePoint = { day: string; sales: number; previous: number };

export default function SalesChart({
  points,
  currentTotal,
  previousTotal,
}: {
  points: RevenuePoint[];
  currentTotal: number;
  previousTotal: number;
}) {
  const width = 660,
    height = 205,
    left = 48,
    right = 8,
    top = 15,
    bottom = 28;
  const maximum = Math.max(1, ...points.flatMap((point) => [point.sales, point.previous]));
  const x = (index: number) =>
    left + (index * (width - left - right)) / Math.max(points.length - 1, 1);
  const y = (value: number) =>
    top + ((maximum - value) * (height - top - bottom)) / maximum;
  const line = (key: "sales" | "previous") =>
    points.map((point, index) => `${index ? "L" : "M"} ${x(index)} ${y(point[key])}`).join(" ");
  const area = points.length
    ? `${line("sales")} L ${x(points.length - 1)} ${height - bottom} L ${x(0)} ${height - bottom} Z`
    : "";
  const money = (value: number) => new Intl.NumberFormat(undefined, {
    style: "currency", currency: "USD", maximumFractionDigits: 0,
  }).format(value);
  const change = previousTotal > 0
    ? ((currentTotal - previousTotal) / previousTotal) * 100
    : null;

  return (
    <section className="panel-v2 sales-panel">
      <div className="section-heading">
        <div>
          <h2>Sales overview</h2>
          <p>Recorded sales over the last seven days</p>
        </div>
        <span className="select-control"><Icon name="calendar" size={15} /> Last 7 days</span>
      </div>
      <div className="chart-summary">
        <strong>{money(currentTotal)}</strong>
        {change !== null && <span className={change >= 0 ? "metric-change" : "metric-alert"}>
          <Icon name="trend" size={13} /> {change >= 0 ? "+" : ""}{change.toFixed(1)}%
        </span>}
        <small>vs. {money(previousTotal)} previous 7 days</small>
      </div>
      <div className="chart-wrap">
        <svg className="sales-svg" viewBox={`0 0 ${width} ${height}`} role="img" aria-label="Sales chart for the last seven days">
          <defs>
            <linearGradient id="salesFill" x1="0" x2="0" y1="0" y2="1">
              <stop offset="0%" stopColor="#5b6df5" stopOpacity=".18" />
              <stop offset="100%" stopColor="#5b6df5" stopOpacity="0" />
            </linearGradient>
          </defs>
          {[0, 1, 2, 3].map((step) => {
            const yy = top + step * ((height - top - bottom) / 3);
            const value = maximum * (1 - step / 3);
            return <g key={step}>
              <line x1={left} x2={width} y1={yy} y2={yy} stroke="#edf0f5" strokeDasharray="4 5" />
              <text x="0" y={yy + 4}>{money(value)}</text>
            </g>;
          })}
          {area && <path d={area} fill="url(#salesFill)" />}
          {points.length > 0 && <>
            <path d={line("previous")} fill="none" stroke="#c8cdef" strokeWidth="2" strokeDasharray="5 6" strokeLinecap="round" strokeLinejoin="round" />
            <path d={line("sales")} fill="none" stroke="#596cf4" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />
          </>}
          {points.map((point, index) => <g key={`${point.day}-${index}`}>
            <circle cx={x(index)} cy={y(point.sales)} r="4" fill="#fff" stroke="#596cf4" strokeWidth="2.5" />
            <text x={x(index)} y={height - 5} textAnchor="middle">{point.day}</text>
          </g>)}
        </svg>
      </div>
      <div className="chart-legend">
        <span><i className="legend-dot current" />This 7 days</span>
        <span><i className="legend-dot previous" />Previous 7 days</span>
      </div>
    </section>
  );
}
