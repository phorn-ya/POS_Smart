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
  imageUrl?: string;
  categoryId?: number;
};
type CartItem = {
  productId: number;
  name: string;
  price: number;
  quantity: number;
  barcode?: string;
};
type Cart = { items: CartItem[]; total: number };
const colors = ["peach", "lavender", "mint", "blue", "sand", "rose"];

export default function POS({
  session,
}: {
  session: { displayName?: string };
}) {
  const [cartId, setCartId] = useState("");
  const [cart, setCart] = useState<Cart | null>(null);
  const [barcode, setBarcode] = useState("");
  const [search, setSearch] = useState("");
  const [stockFilter, setStockFilter] = useState<"all" | "available" | "low">(
    "all",
  );
  const [products, setProducts] = useState<Product[]>([]);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);

  async function loadProducts() {
    const response = await apiClient.get("/api/products");
    setProducts(response.data.filter((product: Product) => product.active));
  }

  useEffect(() => {
    apiClient
      .post("/api/carts")
      .then((r) => {
        setCartId(r.data.id);
        setCart(r.data);
      })
      .catch((e) => setError(e.message));
    loadProducts().catch((e) => setError(e.message));
  }, []);

  const filteredProducts = useMemo(
    () =>
      products.filter((product) => {
        const matchesSearch = `${product.name} ${product.barcode}`
          .toLowerCase()
          .includes(search.toLowerCase());
        const matchesStock =
          stockFilter === "all" ||
          (stockFilter === "available"
            ? product.stock > 0
            : product.stock > 0 && product.stock <= 10);
        return matchesSearch && matchesStock;
      }),
    [products, search, stockFilter],
  );

  async function addToCart(value: string) {
    if (!value || !cartId || busy) return;
    setBusy(true);
    setError("");
    try {
      const r = await apiClient.post(`/api/carts/${cartId}/scan`, {
        barcode: value,
      });
      setCart(r.data);
      setBarcode("");
    } catch (e: any) {
      setError(
        e.response?.data?.message || e.message || "Unable to add this product",
      );
    } finally {
      setBusy(false);
    }
  }
  async function scan(event: FormEvent) {
    event.preventDefault();
    await addToCart(barcode);
  }
  async function setQuantity(productId: number, quantity: number) {
    if (!cartId) return;
    try {
      const r =
        quantity <= 0
          ? await apiClient.delete(`/api/carts/${cartId}/items/${productId}`)
          : await apiClient.put(
              `/api/carts/${cartId}/items/${productId}/quantity`,
              { quantity },
            );
      if (quantity > 0) setCart(r.data);
      else
        setCart(
          await apiClient
            .get(`/api/carts/${cartId}`)
            .then((response) => response.data),
        );
    } catch (e: any) {
      setError(e.response?.data?.message || e.message);
    }
  }
  async function checkout() {
    if (!cartId || busy) return;
    setBusy(true);
    setNotice("");
    setError("");
    try {
      const r = await apiClient.post(`/api/carts/${cartId}/checkout`, {
        paymentMethod: "Cash",
        cashierName: session.displayName,
      });
      setNotice(`Sale ${r.data.receiptNumber} completed successfully.`);
      const nextCart = await apiClient.post("/api/carts");
      setCartId(nextCart.data.id);
      setCart(nextCart.data);
      await loadProducts();
    } catch (e: any) {
      setError(e.response?.data?.message || e.message);
    } finally {
      setBusy(false);
    }
  }

  const itemCount =
    cart?.items?.reduce((sum, item) => sum + item.quantity, 0) || 0;
  return (
    <div className="pos-screen">
      <div className="pos-heading">
        <div>
          <span className="eyebrow">SMARTPOS / REGISTER</span>
          <h1>Point of sale</h1>
          <p>Select products to add them to the current order.</p>
        </div>
        <div className="register-status">
          <i /> {cartId ? "POS ready" : "Connecting to POS"}
        </div>
      </div>
      <div className="pos-layout">
        <section className="panel-v2 pos-catalog">
          <div className="pos-catalog-head">
            <div>
              <h2>Products</h2>
              <p>{products.length} products available</p>
            </div>
            <span className="pos-stock-tag">
              <i /> In stock
            </span>
          </div>
          <div className="pos-toolbar">
            <label className="pos-search">
              <Icon name="search" size={17} />
              <input
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="Search by product or barcode..."
              />
              <kbd>⌘ K</kbd>
            </label>
            <select
              aria-label="Filter products by stock"
              value={stockFilter}
              onChange={(e) =>
                setStockFilter(e.target.value as typeof stockFilter)
              }
            >
              <option value="all">All products</option>
              <option value="available">In stock</option>
              <option value="low">Low stock</option>
            </select>
          </div>
          <form className="pos-barcode" onSubmit={scan}>
            <span className="barcode-icon">⌗</span>
            <input
              value={barcode}
              onChange={(e) => setBarcode(e.target.value)}
              placeholder="Scan barcode or enter product code"
            />
            <button className="pos-add-code" disabled={!barcode || busy}>
              <Icon name="plus" size={15} /> Add item
            </button>
          </form>
          {error && <div className="inline-error">{error}</div>}
          {notice && <div className="success-banner">{notice}</div>}
          <div className="pos-product-grid">
            {filteredProducts.map((product, index) => (
              <button
                className="pos-product-card"
                key={product.id}
                onClick={() => addToCart(product.barcode)}
                disabled={busy || product.stock <= 0}
              >
                <span
                  className={`pos-product-image ${colors[index % colors.length]}`}
                >
                  {product.imageUrl ? (
                    <img src={product.imageUrl} alt="" />
                  ) : (
                    <Icon name="package" size={27} />
                  )}
                  <span className="pos-product-add">
                    <Icon name="plus" size={16} />
                  </span>
                </span>
                <span className="pos-product-meta">
                  <b>{product.name}</b>
                  <small>SKU {product.barcode}</small>
                  <span>
                    <strong>${Number(product.price).toFixed(2)}</strong>
                    <em>{product.stock} in stock</em>
                  </span>
                </span>
              </button>
            ))}
            {filteredProducts.length === 0 && (
              <div className="pos-empty">
                <span>
                  <Icon name="box" size={22} />
                </span>
                <b>No products found</b>
                <small>Try another name or barcode.</small>
              </div>
            )}
          </div>
        </section>
        <aside className="panel-v2 pos-cart">
          <div className="pos-cart-header">
            <span>
              <Icon name="cart" size={18} />
            </span>
            <div>
              <h2>Current order</h2>
              <p>Order #{cartId ? cartId.slice(0, 8).toUpperCase() : "—"}</p>
            </div>
            <b className="cart-count">{itemCount}</b>
          </div>
          <div className="pos-cart-body">
            {(cart?.items || []).map((item) => (
              <div className="pos-cart-item" key={item.productId}>
                <span className="cart-item-thumb">
                  <Icon name="package" size={17} />
                </span>
                <div className="cart-item-details">
                  <b>{item.name}</b>
                  <small>${Number(item.price).toFixed(2)} each</small>
                  <div className="cart-qty">
                    <button
                      onClick={() =>
                        setQuantity(item.productId, item.quantity - 1)
                      }
                      aria-label="Decrease quantity"
                    >
                      −
                    </button>
                    <span>{item.quantity}</span>
                    <button
                      onClick={() =>
                        setQuantity(item.productId, item.quantity + 1)
                      }
                      aria-label="Increase quantity"
                    >
                      +
                    </button>
                  </div>
                </div>
                <strong>
                  ${Number(item.price * item.quantity).toFixed(2)}
                </strong>
              </div>
            ))}
            {!cart?.items?.length && (
              <div className="pos-cart-empty">
                <span>
                  <Icon name="cart" size={23} />
                </span>
                <b>Your cart is empty</b>
                <small>
                  Select a product or scan a barcode to get started.
                </small>
              </div>
            )}
          </div>
          <div className="pos-order-summary">
            <div>
              <span>Subtotal</span>
              <b>${Number(cart?.total || 0).toFixed(2)}</b>
            </div>
            <div>
              <span>
                Tax <small>(included)</small>
              </span>
              <b>$0.00</b>
            </div>
            <div className="pos-total">
              <strong>Total due</strong>
              <strong>${Number(cart?.total || 0).toFixed(2)}</strong>
            </div>
            <button
              className="pos-checkout"
              disabled={!cart?.items?.length}
              onClick={checkout}
            >
              Complete sale <Icon name="arrow" size={16} />
            </button>
            <p>
              <Icon name="credit" size={13} /> Cash, card, and contactless
              accepted
            </p>
          </div>
        </aside>
      </div>
    </div>
  );
}
