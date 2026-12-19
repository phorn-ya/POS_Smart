import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";

export default function Dashboard() {
  const [data, setData] = useState<any>(null);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/reports/dashboard")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  if (!data) return <p>Loading dashboard…</p>;
  return (
    <div className="metric-grid">
      <Metric label="Revenue today" value={money(data.today?.netRevenue)} />
      <Metric label="Transactions" value={data.today?.transactions ?? 0} />
      <Metric label="Week revenue" value={money(data.week?.netRevenue)} />
      <Metric label="Low stock" value={data.lowStockProducts?.length ?? 0} />
    </div>
  );
}
function Metric({ label, value }: { label: string; value: any }) {
  return (
    <article className="metric-card">
      <div className="metric-top">
        <span>{label}</span>
      </div>
      <strong>{value}</strong>
    </article>
  );
}
function money(value: any) {
  return new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: "USD",
  }).format(Number(value || 0));
}
