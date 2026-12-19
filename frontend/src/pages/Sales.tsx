import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";
export default function Sales() {
  const [data, setData] = useState<any[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/sales")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  return (
    <section className="panel data-panel">
      <table>
        <thead>
          <tr>
            <th>Receipt</th>
            <th>Cashier</th>
            <th>Status</th>
            <th>Total</th>
          </tr>
        </thead>
        <tbody>
          {data.map((s) => (
            <tr key={s.id}>
              <td>{s.receiptNumber}</td>
              <td>{s.cashierName}</td>
              <td>{s.status}</td>
              <td>${Number(s.total).toFixed(2)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  );
}
