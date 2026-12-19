interface ReceiptProps {
  receiptNumber: string;
  total: number;
  completedAt?: string;
}

export default function Receipt({
  receiptNumber,
  total,
  completedAt,
}: ReceiptProps) {
  return (
    <section className="receipt-modal">
      <h2>SmartPOS receipt</h2>
      <p>{receiptNumber}</p>
      <strong>${Number(total).toFixed(2)}</strong>
      {completedAt && <small>{new Date(completedAt).toLocaleString()}</small>}
    </section>
  );
}
