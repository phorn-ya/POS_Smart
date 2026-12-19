import { FormEvent, useState } from "react";

interface BarcodeInputProps {
  onSubmit: (barcode: string) => void;
  busy?: boolean;
}

export default function BarcodeInput({ onSubmit, busy }: BarcodeInputProps) {
  const [barcode, setBarcode] = useState("");
  function submit(event: FormEvent) {
    event.preventDefault();
    if (barcode.trim()) onSubmit(barcode.trim());
  }
  return (
    <form className="barcode-form" onSubmit={submit}>
      <input
        value={barcode}
        onChange={(event) => setBarcode(event.target.value)}
        placeholder="Scan or type barcode"
      />
      <button className="primary" disabled={busy}>
        Add item
      </button>
    </form>
  );
}
