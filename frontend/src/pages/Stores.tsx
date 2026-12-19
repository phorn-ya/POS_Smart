import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";
export default function Stores() {
  const [data, setData] = useState<any[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/stores")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  return (
    <section className="panel data-panel">
      <table>
        <thead>
          <tr>
            <th>Store</th>
            <th>Address</th>
            <th>Phone</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {data.map((s) => (
            <tr key={s.id}>
              <td>{s.name}</td>
              <td>{s.address || "—"}</td>
              <td>{s.phone || "—"}</td>
              <td>{s.active ? "Active" : "Inactive"}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  );
}
