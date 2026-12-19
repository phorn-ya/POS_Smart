import { useRef, useState } from "react";
import { findProduct } from "../api/products.js";
export default function BarcodeScanner({ onScan }) {
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const ref = useRef(null);
  async function scan(e) {
    e.preventDefault();
    const value = code.trim();
    if (!value || busy) return;
    setBusy(true);
    setError("");
    try {
      onScan(await findProduct(value));
      setCode("");
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
      ref.current?.focus();
    }
  }
  return (
    <form onSubmit={scan} className="scan">
      <label htmlFor="barcode">Barcode scanner / manual entry</label>
      <div>
        <input
          id="barcode"
          ref={ref}
          autoFocus
          value={code}
          onChange={(e) => setCode(e.target.value)}
          placeholder="Try 10001, 10002, 10003"
        />
        <button disabled={busy}>{busy ? "Searching…" : "Add product"}</button>
      </div>
      {error && (
        <p role="alert" className="error">
          {error}
        </p>
      )}
    </form>
  );
}
