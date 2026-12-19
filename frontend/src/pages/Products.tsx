import { FormEvent, useEffect, useMemo, useState } from "react";
import { apiClient } from "../api/axios";
import Icon from "../components/Icon";

type Product = {
  id: number;
  name: string;
  barcode: string;
  price: number;
  stock: number;
  active: boolean;
  categoryId?: number | null;
  imageUrl?: string | null;
};
const swatches = ["peach", "lavender", "mint", "blue", "sand", "rose"];

export default function Products() {
  const [products, setProducts] = useState<Product[]>([]);
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState("All products");
  const [showForm, setShowForm] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [form, setForm] = useState({
    name: "",
    barcode: "",
    price: "",
    stock: "",
    categoryId: "",
  });

  async function loadProducts() {
    setLoading(true);
    try {
      const response = await apiClient.get("/api/products");
      setProducts(response.data);
      setError("");
    } catch (e: any) {
      setError(
        e.response?.data?.message || e.message || "Unable to load products",
      );
    } finally {
      setLoading(false);
    }
  }
  useEffect(() => {
    loadProducts();
  }, []);

  const visibleProducts = useMemo(
    () =>
      products.filter((product) => {
        const matchesSearch = `${product.name} ${product.barcode}`
          .toLowerCase()
          .includes(search.toLowerCase());
        const matchesFilter =
          filter === "All products" ||
          (filter === "Active" ? product.active : !product.active);
        return matchesSearch && matchesFilter;
      }),
    [products, search, filter],
  );

  async function createProduct(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError("");
    try {
      await apiClient.post("/api/products", {
        name: form.name,
        barcode: form.barcode,
        price: Number(form.price),
        stock: Number(form.stock),
        categoryId: form.categoryId ? Number(form.categoryId) : null,
        active: true,
      });
      setForm({ name: "", barcode: "", price: "", stock: "", categoryId: "" });
      setShowForm(false);
      await loadProducts();
    } catch (e: any) {
      setError(
        e.response?.data?.message || e.message || "Unable to create product",
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="products-page">
      <div className="products-intro">
        <p>Manage your catalog, pricing, and product availability.</p>
        <button
          className="primary-button"
          onClick={() => setShowForm(!showForm)}
        >
          <Icon name={showForm ? "close" : "plus"} size={16} />
          {showForm ? "Close form" : "Add product"}
        </button>
      </div>
      {showForm && (
        <form className="panel-v2 product-create-form" onSubmit={createProduct}>
          <div>
            <h2>Add a product</h2>
            <p>Enter the details to add an item to your catalog.</p>
          </div>
          <div className="product-form-grid">
            <label>
              Product name
              <input
                required
                value={form.name}
                onChange={(e) => setForm({ ...form, name: e.target.value })}
                placeholder="e.g. Everyday Tote"
              />
            </label>
            <label>
              Barcode
              <input
                required
                value={form.barcode}
                onChange={(e) => setForm({ ...form, barcode: e.target.value })}
                placeholder="Scan or enter barcode"
              />
            </label>
            <label>
              Price
              <input
                required
                min="0"
                step="0.01"
                type="number"
                value={form.price}
                onChange={(e) => setForm({ ...form, price: e.target.value })}
                placeholder="0.00"
              />
            </label>
            <label>
              Stock
              <input
                required
                min="0"
                step="1"
                type="number"
                value={form.stock}
                onChange={(e) => setForm({ ...form, stock: e.target.value })}
                placeholder="0"
              />
            </label>
            <label>
              Category ID <small>(optional)</small>
              <input
                min="1"
                step="1"
                type="number"
                value={form.categoryId}
                onChange={(e) =>
                  setForm({ ...form, categoryId: e.target.value })
                }
                placeholder="—"
              />
            </label>
          </div>
          <div className="product-form-actions">
            <button
              type="button"
              className="secondary-button"
              onClick={() => setShowForm(false)}
            >
              Cancel
            </button>
            <button className="primary-button" disabled={saving}>
              {saving ? "Saving..." : "Save product"}
            </button>
          </div>
        </form>
      )}
      {error && <div className="inline-error">{error}</div>}
      <section className="panel-v2 products-table-panel">
        <div className="products-toolbar">
          <div>
            <h2>
              All products <span>{products.length}</span>
            </h2>
            <p>A complete view of your store inventory.</p>
          </div>
          <div className="products-filters">
            <label className="products-search">
              <Icon name="search" size={16} />
              <input
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Search products..."
              />
            </label>
            <select
              value={filter}
              onChange={(e) => setFilter(e.target.value)}
              aria-label="Filter products"
            >
              <option>All products</option>
              <option>Active</option>
              <option>Inactive</option>
            </select>
            <button
              className="secondary-button products-export"
              onClick={() => {
                const csv = [
                  "Name,Barcode,Price,Stock,Active",
                  ...visibleProducts.map(
                    (p) =>
                      `"${p.name}","${p.barcode}",${p.price},${p.stock},${p.active}`,
                  ),
                ].join("\n");
                const link = document.createElement("a");
                link.href = URL.createObjectURL(
                  new Blob([csv], { type: "text/csv" }),
                );
                link.download = "smartpos-products.csv";
                link.click();
                URL.revokeObjectURL(link.href);
              }}
            >
              <Icon name="download" size={15} /> Export
            </button>
          </div>
        </div>
        <div className="products-table-scroll">
          <table className="products-table">
            <thead>
              <tr>
                <th>
                  <input type="checkbox" aria-label="Select all products" />
                </th>
                <th>PRODUCT</th>
                <th>SKU / BARCODE</th>
                <th>CATEGORY</th>
                <th>PRICE</th>
                <th>STOCK</th>
                <th>STATUS</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {!loading &&
                visibleProducts.map((product, index) => (
                  <tr key={product.id}>
                    <td>
                      <input
                        type="checkbox"
                        aria-label={`Select ${product.name}`}
                      />
                    </td>
                    <td>
                      <div className="catalog-product">
                        <span
                          className={`catalog-thumb ${swatches[index % swatches.length]}`}
                        >
                          {product.imageUrl ? (
                            <img src={product.imageUrl} alt="" />
                          ) : (
                            product.name.slice(0, 1).toUpperCase()
                          )}
                        </span>
                        <span>
                          <b>{product.name}</b>
                          <small>
                            Product #{String(product.id).padStart(4, "0")}
                          </small>
                        </span>
                      </div>
                    </td>
                    <td className="catalog-sku">{product.barcode}</td>
                    <td>
                      <span className="category-chip">
                        {product.categoryId
                          ? `Category ${product.categoryId}`
                          : "Uncategorized"}
                      </span>
                    </td>
                    <td className="catalog-price">
                      ${Number(product.price).toFixed(2)}
                    </td>
                    <td>
                      <span
                        className={`catalog-stock ${product.stock <= 10 ? "stock-warning" : ""}`}
                      >
                        {product.stock} <small>units</small>
                      </span>
                    </td>
                    <td>
                      <span
                        className={`catalog-status ${product.active ? "active" : "inactive"}`}
                      >
                        <i />
                        {product.active ? "Active" : "Inactive"}
                      </span>
                    </td>
                    <td>
                      <button
                        className="product-row-more"
                        aria-label={`More options for ${product.name}`}
                      >
                        <Icon name="more" size={17} />
                      </button>
                    </td>
                  </tr>
                ))}
              {loading && (
                <tr>
                  <td colSpan={8}>
                    <div className="products-table-state">
                      <span className="spinner" />
                      Loading products...
                    </div>
                  </td>
                </tr>
              )}
              {!loading && visibleProducts.length === 0 && (
                <tr>
                  <td colSpan={8}>
                    <div className="products-table-state">
                      <span>
                        <Icon name="box" size={20} />
                      </span>
                      <b>
                        {search ? "No matching products" : "No products yet"}
                      </b>
                      <small>
                        {search
                          ? "Try another product name or barcode."
                          : "Add your first product to start building your catalog."}
                      </small>
                    </div>
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        <div className="products-table-foot">
          <span>
            Showing{" "}
            <b>
              {visibleProducts.length ? 1 : 0}–{visibleProducts.length}
            </b>{" "}
            of <b>{visibleProducts.length}</b> products
          </span>
          <div>
            <button disabled>Previous</button>
            <button disabled>Next</button>
          </div>
        </div>
      </section>
    </div>
  );
}
