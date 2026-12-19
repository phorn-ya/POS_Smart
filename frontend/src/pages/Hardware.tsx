import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";

export default function Hardware() {
  const [data, setData] = useState<any[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/hardware")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  return (
    <section className="panel data-panel">
      <table>
        <thead>
          <tr>
            <th>Device</th>
            <th>Type</th>
            <th>Serial</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {data.map((d) => (
            <tr key={d.id}>
              <td>{d.name}</td>
              <td>{d.type}</td>
              <td>{d.serialNumber}</td>
              <td>{d.status}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  );
}
