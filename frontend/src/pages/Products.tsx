import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";
export default function Products() {
  const [data, setData] = useState<any[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/products")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  return (
    <section className="panel data-panel">
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Product</th>
              <th>Barcode</th>
              <th>Price</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {data.map((p) => (
              <tr key={p.id}>
                <td>
                  <b>{p.name}</b>
                </td>
                <td>{p.barcode}</td>
                <td>${Number(p.price).toFixed(2)}</td>
                <td>{p.active ? "Active" : "Inactive"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}
