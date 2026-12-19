import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";
export default function Reports() {
  const [data, setData] = useState<any>(null);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/reports/dashboard")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  if (!data) return <p>Loading reports…</p>;
  return (
    <div className="metric-grid">
      <article className="metric-card">
        <span>Today</span>
        <strong>${Number(data.today?.netRevenue || 0).toFixed(2)}</strong>
      </article>
      <article className="metric-card">
        <span>Week</span>
        <strong>${Number(data.week?.netRevenue || 0).toFixed(2)}</strong>
      </article>
      <article className="metric-card">
        <span>Month</span>
        <strong>${Number(data.month?.netRevenue || 0).toFixed(2)}</strong>
      </article>
    </div>
  );
}
