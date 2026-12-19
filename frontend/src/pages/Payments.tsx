import { useEffect, useMemo, useState } from "react";
import { apiClient } from "../api/axios";
import Icon from "../components/Icon";

type Payment = { id: string; saleId?: string | null; amount: number; method: string; status: string; providerReference?: string | null; createdAt: string; refundedAmount?: number };

export default function Payments({ onNavigate }: { onNavigate: (page: "Point of Sale") => void }) {
  const [data, setData] = useState<Payment[]>([]);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("All statuses");
  const [methodFilter, setMethodFilter] = useState("All methods");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  async function loadPayments() {
    setLoading(true);
    try { const response = await apiClient.get("/api/payments"); setData(response.data); setError(""); }
    catch (e: any) { setError(e.message || "Unable to load payments"); }
    finally { setLoading(false); }
  }
  useEffect(() => { loadPayments(); }, []);

  const filtered = useMemo(() => data.filter((payment) => {
    const matchesSearch = `${payment.id} ${payment.saleId || ""} ${payment.providerReference || ""}`.toLowerCase().includes(search.toLowerCase());
    const matchesStatus = statusFilter === "All statuses" || payment.status.toLowerCase() === statusFilter.toLowerCase();
    const matchesMethod = methodFilter === "All methods" || payment.method.toLowerCase() === methodFilter.toLowerCase();
    return matchesSearch && matchesStatus && matchesMethod;
  }), [data, search, statusFilter, methodFilter]);

  const completed = data.filter((payment) => payment.status.toLowerCase() === "completed");
  const totalProcessed = completed.reduce((sum, payment) => sum + payment.amount, 0);
  const pending = data.filter((payment) => payment.status.toLowerCase() === "pending").length;
  const refunds = data.reduce((sum, payment) => sum + Number(payment.refundedAmount || 0), 0);
  const currency = (value: number) => new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(value);

  return <div className="payments-page">
    <div className="payments-intro"><p>Track transactions, payment statuses, and refunds across your store.</p><div><button className="payments-refresh" onClick={loadPayments} disabled={loading}><Icon name="trend" size={15}/> Refresh</button><button className="primary-button" onClick={() => onNavigate("Point of Sale")}><Icon name="plus" size={16}/> New sale</button></div></div>
    {error && <div className="inline-error">{error}</div>}
    <div className="payments-summary"><article><span className="payment-stat-icon blue"><Icon name="credit" size={18}/></span><div><small>Processed payments</small><strong>{loading ? "—" : currency(totalProcessed)}</strong><span>{completed.length} completed transactions</span></div></article><article><span className="payment-stat-icon violet"><Icon name="receipt" size={18}/></span><div><small>Total transactions</small><strong>{loading ? "—" : data.length}</strong><span>All recorded payments</span></div></article><article><span className="payment-stat-icon amber"><Icon name="clock" size={18}/></span><div><small>Pending</small><strong>{loading ? "—" : pending}</strong><span>Awaiting completion</span></div></article><article><span className="payment-stat-icon rose"><Icon name="arrow" size={18}/></span><div><small>Refunded</small><strong>{loading ? "—" : currency(refunds)}</strong><span>Refunds issued</span></div></article></div>
    <section className="panel-v2 payments-panel"><div className="payments-panel-heading"><div><h2>Transactions</h2><p>Review and monitor payments processed through your register.</p></div><button className="payments-export" disabled={!filtered.length} onClick={() => { const csv = ["Payment ID,Sale ID,Method,Status,Amount,Created", ...filtered.map((payment) => `"${payment.id}","${payment.saleId || ""}","${payment.method}","${payment.status}",${payment.amount},"${payment.createdAt}"`)].join("\n"); const link = document.createElement("a"); link.href = URL.createObjectURL(new Blob([csv], { type: "text/csv" })); link.download = "smartpos-payments.csv"; link.click(); URL.revokeObjectURL(link.href); }}><Icon name="download" size={15}/> Export</button></div>
      <div className="payments-toolbar"><label className="payments-search"><Icon name="search" size={16}/><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Search payment or sale ID..."/></label><div><select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} aria-label="Filter by payment status"><option>All statuses</option><option>Completed</option><option>Pending</option><option>Failed</option><option>Refunded</option><option>Cancelled</option></select><select value={methodFilter} onChange={(e) => setMethodFilter(e.target.value)} aria-label="Filter by payment method"><option>All methods</option><option>Cash</option><option>Card</option><option>MobileWallet</option></select></div></div>
      <div className="payments-table-scroll"><table className="payments-table"><thead><tr><th>PAYMENT</th><th>METHOD</th><th>STATUS</th><th>AMOUNT</th><th>CREATED</th><th/></tr></thead><tbody>
        {!loading && filtered.map((payment) => <tr key={payment.id}><td><div className="payment-id-cell"><span><Icon name="receipt" size={16}/></span><div><b>{payment.id.slice(0, 12)}</b><small>{payment.saleId ? `Sale ${payment.saleId}` : "In-store transaction"}</small></div></div></td><td><span className="payment-method"><Icon name={payment.method.toLowerCase().includes("cash") ? "credit" : "credit"} size={15}/>{payment.method}</span></td><td><span className={`payment-status ${payment.status.toLowerCase()}`}><i/>{payment.status}</span></td><td className="payment-amount">{currency(payment.amount)}</td><td className="payment-created">{new Date(payment.createdAt).toLocaleString([], { month: "short", day: "numeric", year: "numeric", hour: "numeric", minute: "2-digit" })}</td><td><button className="payment-more" aria-label="Payment details"><Icon name="more" size={17}/></button></td></tr>)}
        {loading && <tr><td colSpan={6}><div className="payments-empty"><span className="spinner"/>Loading transactions...</div></td></tr>}
        {!loading && filtered.length === 0 && <tr><td colSpan={6}><div className="payments-empty"><span><Icon name={search || data.length ? "search" : "credit"} size={20}/></span><b>{search || statusFilter !== "All statuses" || methodFilter !== "All methods" ? "No matching payments" : "No payments yet"}</b><small>{search || statusFilter !== "All statuses" || methodFilter !== "All methods" ? "Try changing your search or filters." : "Payments from completed sales will appear here."}</small>{!data.length && <button className="primary-button" onClick={() => onNavigate("Point of Sale")}><Icon name="plus" size={15}/> Start a sale</button>}</div></td></tr>}
      </tbody></table></div><div className="payments-footer"><span>Showing <b>{filtered.length}</b> of <b>{data.length}</b> transactions</span><span>Payment records update automatically <i/></span></div>
    </section>
  </div>;
}
