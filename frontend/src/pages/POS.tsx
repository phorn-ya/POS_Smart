import { FormEvent, useEffect, useState } from "react";
import { apiClient } from "../api/axios";

export default function POS({
  session,
}: {
  session: { displayName?: string };
}) {
  const [cartId, setCartId] = useState("");
  const [cart, setCart] = useState<any>(null);
  const [barcode, setBarcode] = useState("");
  const [error, setError] = useState("");
  useEffect(() => {
    apiClient
      .post("/api/carts")
      .then((r) => {
        setCartId(r.data.id);
        setCart(r.data);
      })
      .catch((e) => setError(e.message));
  }, []);
  async function scan(e: FormEvent) {
    e.preventDefault();
    if (!barcode || !cartId) return;
    try {
      const r = await apiClient.post(`/api/carts/${cartId}/scan`, { barcode });
      setCart(r.data);
      setBarcode("");
    } catch (e: any) {
      setError(e.message);
    }
  }
  async function checkout() {
    try {
      const r = await apiClient.post(`/api/carts/${cartId}/checkout`, {
        paymentMethod: "Cash",
        cashierName: session.displayName,
      });
      setCart(r.data);
      alert(`Sale complete: ${r.data.receiptNumber}`);
    } catch (e: any) {
      setError(e.message);
    }
  }
  return (
    <div className="checkout-layout">
      <section className="panel register-panel">
        <h2>New sale</h2>
        <form className="barcode-form" onSubmit={scan}>
          <input
            id="barcode-entry"
            value={barcode}
            onChange={(e) => setBarcode(e.target.value)}
            placeholder="Scan or type barcode"
          />
          <button className="primary">Add item</button>
        </form>
        {error && <div className="inline-error">{error}</div>}
        {(cart?.items || []).map((item: any) => (
          <div className="cart-row" key={item.productId}>
            <b>{item.name}</b>
            <span>Qty {item.quantity}</span>
            <b>${Number(item.price * item.quantity).toFixed(2)}</b>
          </div>
        ))}
        {cart?.items?.length === 0 && (
          <p className="empty-copy">Scan a product to begin.</p>
        )}
      </section>
      <aside className="panel payment-panel">
        <h2>Order summary</h2>
        <div className="total-line">
          <span>Total</span>
          <strong>${Number(cart?.total || 0).toFixed(2)}</strong>
        </div>
        <button
          className="primary pay-button"
          disabled={!cart?.items?.length}
          onClick={checkout}
        >
          Complete sale
        </button>
      </aside>
    </div>
  );
}
