import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";
export default function Inventory() {
  const [data, setData] = useState<any[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .get("/api/inventory")
      .then((r) => setData(r.data))
      .catch((e) => setError(e.message));
  }, []);
  if (error) return <div className="error-state">{error}</div>;
  return (
    <section className="panel data-panel">
      <table>
        <thead>
          <tr>
            <th>Product</th>
            <th>Store</th>
            <th>Quantity</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {data.map((p, i) => (
            <tr key={`${p.storeId}-${p.productId}-${i}`}>
              <td>{p.productName}</td>
              <td>{p.storeName}</td>
              <td>{p.quantity}</td>
              <td>{p.lowStock ? "Low stock" : "Healthy"}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  );
}
