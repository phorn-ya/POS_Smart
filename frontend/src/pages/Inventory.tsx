import { FormEvent, useEffect, useMemo, useState } from "react";
import { apiClient } from "../api/axios";
import Icon from "../components/Icon";

type Balance = {
  storeId: number;
  storeName: string;
  productId: number;
  productName: string;
  quantity: number;
  lowStockThreshold: number;
  lowStock: boolean;
};
type Product = { id: number; barcode: string };

export default function Inventory() {
  const [data, setData] = useState<Balance[]>([]);
  const [products, setProducts] = useState<Product[]>([]);
  const [search, setSearch] = useState("");
  const [storeFilter, setStoreFilter] = useState("all");
  const [stockFilter, setStockFilter] = useState<"all" | "low">("all");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [restockRow, setRestockRow] = useState<Balance | null>(null);
  const [quantity, setQuantity] = useState("10");
  const [saving, setSaving] = useState(false);

  async function loadInventory() {
    setLoading(true);
    try {
      const [inventoryResponse, productResponse] = await Promise.all([
        apiClient.get("/api/inventory"),
        apiClient.get("/api/products"),
      ]);
      setData(inventoryResponse.data);
      setProducts(productResponse.data);
      setError("");
    } catch (e: any) {
      setError(
        e.response?.data?.message || e.message || "Unable to load inventory",
      );
    } finally {
      setLoading(false);
    }
  }
  useEffect(() => {
    loadInventory();
  }, []);

  const stores = useMemo(
    () =>
      Array.from(
        new Map(data.map((row) => [row.storeId, row.storeName])).entries(),
      ),
    [data],
  );
  const filtered = useMemo(
    () =>
      data.filter((row) => {
        const matchesSearch =
          `${row.productName} ${products.find((p) => p.id === row.productId)?.barcode || ""}`
            .toLowerCase()
            .includes(search.toLowerCase());
        const matchesStore =
          storeFilter === "all" || row.storeId === Number(storeFilter);
        const matchesStock = stockFilter === "all" || row.lowStock;
        return matchesSearch && matchesStore && matchesStock;
      }),
    [data, products, search, storeFilter, stockFilter],
  );

  const totalUnits = filtered.reduce((total, row) => total + row.quantity, 0);
  const lowStockCount = filtered.filter((row) => row.lowStock).length;
  const stockedItems = filtered.filter((row) => row.quantity > 0).length;

  async function addStock(event: FormEvent) {
    event.preventDefault();
    if (!restockRow || Number(quantity) < 1) return;
    setSaving(true);
    setError("");
    try {
      await apiClient.post("/api/inventory/stock-in", {
        storeId: restockRow.storeId,
        productId: restockRow.productId,
        quantity: Number(quantity),
        reference: "Manual restock",
        note: "Stock updated from inventory dashboard",
      });
      setRestockRow(null);
      setQuantity("10");
      await loadInventory();
    } catch (e: any) {
      setError(
        e.response?.data?.message || e.message || "Unable to update stock",
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="inventory-page">
      <div className="inventory-intro">
        <div>
          <p>Keep stock levels healthy across every store location.</p>
        </div>
        <button
          className="inventory-refresh"
          onClick={loadInventory}
          disabled={loading}
        >
          <Icon name="trend" size={15} /> Refresh data
        </button>
      </div>
      <div className="inventory-summary">
        <article className="inventory-stat">
          <span className="inventory-stat-icon violet">
            <Icon name="box" size={18} />
          </span>
          <div>
            <small>Products tracked</small>
            <strong>
              {loading
                ? "—"
                : new Set(filtered.map((row) => row.productId)).size}
            </strong>
            <span>Across {stores.length} store locations</span>
          </div>
        </article>
        <article className="inventory-stat">
          <span className="inventory-stat-icon blue">
            <Icon name="layers" size={18} />
          </span>
          <div>
            <small>Total units in stock</small>
            <strong>{loading ? "—" : totalUnits.toLocaleString()}</strong>
            <span>{stockedItems} stocked product locations</span>
          </div>
        </article>
        <article className="inventory-stat">
          <span className="inventory-stat-icon amber">
            <Icon name="bell" size={18} />
          </span>
          <div>
            <small>Low stock alerts</small>
            <strong className={lowStockCount ? "stat-warning" : ""}>
              {loading ? "—" : lowStockCount}
            </strong>
            <span>
              {lowStockCount
                ? "Items need a restock"
                : "All stock levels look good"}
            </span>
          </div>
        </article>
      </div>
      {error && <div className="inline-error">{error}</div>}
      <section className="panel-v2 inventory-table-panel">
        <div className="inventory-table-heading">
          <div>
            <h2>Stock by location</h2>
            <p>
              Monitor availability and replenish products before they run out.
            </p>
          </div>
          <button
            className="inventory-outline-button"
            onClick={() =>
              setStockFilter(stockFilter === "low" ? "all" : "low")
            }
          >
            <Icon name="bell" size={15} />
            {stockFilter === "low" ? "Show all stock" : "Low stock only"}
            <span className="inventory-filter-count">{lowStockCount}</span>
          </button>
        </div>
        <div className="inventory-toolbar">
          <div className="inventory-tabs">
            <button
              className={stockFilter === "all" ? "selected" : ""}
              onClick={() => setStockFilter("all")}
            >
              All locations <span>{data.length}</span>
            </button>
            <button
              className={stockFilter === "low" ? "selected" : ""}
              onClick={() => setStockFilter("low")}
            >
              Needs attention{" "}
              <span>{data.filter((row) => row.lowStock).length}</span>
            </button>
          </div>
          <div className="inventory-controls">
            <label className="inventory-search">
              <Icon name="search" size={16} />
              <input
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Search product or barcode..."
              />
            </label>
            <select
              value={storeFilter}
              onChange={(e) => setStoreFilter(e.target.value)}
              aria-label="Filter by store"
            >
              <option value="all">All stores</option>
              {stores.map(([id, name]) => (
                <option value={id} key={id}>
                  {name}
                </option>
              ))}
            </select>
          </div>
        </div>
        <div className="inventory-table-scroll">
          <table className="inventory-table">
            <thead>
              <tr>
                <th>PRODUCT</th>
                <th>LOCATION</th>
                <th>QUANTITY AVAILABLE</th>
                <th>STOCK LEVEL</th>
                <th>STATUS</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {!loading &&
                filtered.map((row, index) => {
                  const percent = Math.min(
                    100,
                    row.lowStockThreshold
                      ? (row.quantity / (row.lowStockThreshold * 3)) * 100
                      : 100,
                  );
                  const barcode = products.find(
                    (p) => p.id === row.productId,
                  )?.barcode;
                  return (
                    <tr key={`${row.storeId}-${row.productId}`}>
                      <td>
                        <div className="inventory-product">
                          <span
                            className={`inventory-product-icon shade-${index % 4}`}
                          >
                            <Icon name="package" size={17} />
                          </span>
                          <span>
                            <b>{row.productName}</b>
                            <small>
                              {barcode
                                ? `SKU ${barcode}`
                                : `Product #${row.productId}`}
                            </small>
                          </span>
                        </div>
                      </td>
                      <td>
                        <span className="inventory-location">
                          <Icon name="store" size={15} />
                          {row.storeName}
                        </span>
                      </td>
                      <td>
                        <div
                          className={`inventory-quantity ${row.quantity === 0 ? "zero" : row.lowStock ? "low" : ""}`}
                        >
                          <strong>{row.quantity}</strong>
                          <span>units</span>
                        </div>
                      </td>
                      <td>
                        <div className="stock-progress">
                          <span>
                            <i
                              className={row.lowStock ? "low" : ""}
                              style={{ width: `${percent}%` }}
                            />
                          </span>
                          <small>Reorder at {row.lowStockThreshold}</small>
                        </div>
                      </td>
                      <td>
                        <span
                          className={`inventory-status ${row.quantity === 0 ? "out" : row.lowStock ? "low" : "healthy"}`}
                        >
                          <i />
                          {row.quantity === 0
                            ? "Out of stock"
                            : row.lowStock
                              ? "Low stock"
                              : "Healthy"}
                        </span>
                      </td>
                      <td>
                        <button
                          className="inventory-row-action"
                          onClick={() => {
                            setRestockRow(row);
                            setQuantity(
                              String(
                                Math.max(
                                  10,
                                  row.lowStockThreshold * 2 - row.quantity,
                                ),
                              ),
                            );
                          }}
                        >
                          Restock <Icon name="arrow" size={13} />
                        </button>
                      </td>
                    </tr>
                  );
                })}
              {loading && (
                <tr>
                  <td colSpan={6}>
                    <div className="inventory-empty">
                      <span className="spinner" />
                      Loading stock levels...
                    </div>
                  </td>
                </tr>
              )}
              {!loading && filtered.length === 0 && (
                <tr>
                  <td colSpan={6}>
                    <div className="inventory-empty">
                      <span>
                        <Icon name="box" size={20} />
                      </span>
                      <b>No inventory matches</b>
                      <small>
                        Adjust your search or store filters and try again.
                      </small>
                    </div>
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        <div className="inventory-table-footer">
          <span>
            Showing <b>{filtered.length}</b> of <b>{data.length}</b> product
            locations
          </span>
          <span>
            Inventory syncs automatically <i />
          </span>
        </div>
      </section>
      {restockRow && (
        <div className="modal-backdrop" onClick={() => setRestockRow(null)}>
          <form
            className="inventory-restock-modal"
            onClick={(event) => event.stopPropagation()}
            onSubmit={addStock}
          >
            <button
              type="button"
              className="modal-close"
              onClick={() => setRestockRow(null)}
            >
              ×
            </button>
            <span className="restock-modal-icon">
              <Icon name="warehouse" size={20} />
            </span>
            <h2>Restock product</h2>
            <p>
              {restockRow.productName} · {restockRow.storeName}
            </p>
            <label>
              Units to add
              <input
                type="number"
                min="1"
                required
                value={quantity}
                onChange={(e) => setQuantity(e.target.value)}
              />
            </label>
            <div className="restock-current">
              <span>Current stock</span>
              <b>{restockRow.quantity} units</b>
            </div>
            <button className="primary-button" disabled={saving}>
              {saving ? "Updating stock..." : "Confirm stock-in"}
            </button>
          </form>
        </div>
      )}
    </div>
  );
}
