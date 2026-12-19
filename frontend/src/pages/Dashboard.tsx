import { useEffect, useMemo, useState } from "react";
import { apiClient } from "../api/axios";
import Icon from "../components/Icon";
import MetricCard from "../components/dashboard/MetricCard";
import SalesChart, { type RevenuePoint } from "../components/dashboard/SalesChart";
import RecentOrders, { type RecentSale } from "../components/dashboard/RecentOrders";
import {
  BestSellers,
  LowStockPanel,
  type BestSeller,
  type LowStockProduct,
} from "../components/dashboard/InventoryPanels";

type Page = "Point of Sale" | "Products" | "Inventory" | "Sales";
type RevenueSummary = { netRevenue: number; transactions: number };
type DashboardReport = {
  today: RevenueSummary;
  month: RevenueSummary;
  totalTransactions: number;
  bestSellingProducts: BestSeller[];
  lowStockProducts: LowStockProduct[];
};
type Sale = RecentSale & { total: number };

const currency = (amount: number) => new Intl.NumberFormat(undefined, {
  style: "currency", currency: "USD", maximumFractionDigits: 2,
}).format(amount);

function localDayKey(date: Date) {
  return `${date.getFullYear()}-${date.getMonth()}-${date.getDate()}`;
}

export default function Dashboard({
  onNavigate,
  displayName,
}: {
  onNavigate: (page: Page) => void;
  displayName?: string;
}) {
  const [report, setReport] = useState<DashboardReport | null>(null);
  const [sales, setSales] = useState<Sale[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [updatedAt, setUpdatedAt] = useState<Date | null>(null);

  async function loadDashboard() {
    setLoading(true);
    setError("");
    try {
      const now = new Date();
      const from = new Date(now);
      from.setDate(from.getDate() - 13);
      from.setHours(0, 0, 0, 0);
      const [reportResponse, salesResponse] = await Promise.all([
        apiClient.get("/api/reports/dashboard"),
        apiClient.get("/api/sales", { params: { from: from.toISOString(), to: now.toISOString() } }),
      ]);
      setReport(reportResponse.data);
      setSales(salesResponse.data);
      setUpdatedAt(new Date());
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Unable to load live store data");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { void loadDashboard(); }, []);

  const today = new Date();
  const firstName = displayName?.trim().split(/\s+/)[0] || "";
  const recentSales = sales.slice(0, 4);
  const lowStock = report?.lowStockProducts || [];
  const lowStockCount = new Set(lowStock.map((product) => product.productId)).size;

  const { revenuePoints, thisWeek, lastWeek } = useMemo(() => {
    const dates = Array.from({ length: 14 }, (_, index) => {
      const date = new Date();
      date.setHours(0, 0, 0, 0);
      date.setDate(date.getDate() - 13 + index);
      return date;
    });
    const totals = new Map(dates.map((date) => [localDayKey(date), 0]));
    for (const sale of sales) {
      const date = new Date(sale.completedAt);
      const key = localDayKey(date);
      if (totals.has(key) && sale.status.toLowerCase() !== "voided") {
        totals.set(key, (totals.get(key) || 0) + Number(sale.total));
      }
    }
    const values = dates.map((date) => totals.get(localDayKey(date)) || 0);
    return {
      revenuePoints: dates.slice(7).map((date, index): RevenuePoint => ({
        day: date.toLocaleDateString(undefined, { weekday: "short" }),
        sales: values[index + 7],
        previous: values[index],
      })),
      lastWeek: values.slice(0, 7).reduce((sum, value) => sum + value, 0),
      thisWeek: values.slice(7).reduce((sum, value) => sum + value, 0),
    };
  }, [sales]);

  const metrics = [
    { label: "Total sales", value: report ? currency(report.month.netRevenue) : "—", change: "", note: "net revenue this month", icon: "chart" as const, tone: "blue" },
    { label: "Today's revenue", value: report ? currency(report.today.netRevenue) : "—", change: "", note: `${report?.today.transactions ?? "—"} sales today`, icon: "credit" as const, tone: "violet" },
    { label: "Total orders", value: report ? report.totalTransactions.toLocaleString() : "—", change: "", note: "all recorded sales", icon: "receipt" as const, tone: "cyan" },
    { label: "Low stock products", value: report ? lowStockCount.toLocaleString() : "—", change: lowStockCount ? "Needs attention" : "", note: `${lowStock.length} store locations`, icon: "package" as const, tone: "amber" },
  ];

  function exportOrders() {
    const rows = [
      ["Receipt", "Cashier", "Date", "Amount", "Status"],
      ...sales.map((sale) => [sale.receiptNumber, sale.cashierName, sale.completedAt, String(sale.total), sale.status]),
    ];
    const csv = rows.map((row) => row.map((value) => `"${value.replaceAll('"', '""')}"`).join(",")).join("\n");
    const link = document.createElement("a");
    link.href = URL.createObjectURL(new Blob([csv], { type: "text/csv" }));
    link.download = "smartpos-sales.csv";
    link.click();
    URL.revokeObjectURL(link.href);
  }

  const hour = today.getHours();
  const greeting = hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
  const dateLabel = new Intl.DateTimeFormat(undefined, {
    weekday: "long", month: "long", day: "numeric", year: "numeric",
  }).format(today).toUpperCase();

  return (
    <div className="dashboard-v2">
      <div className="dashboard-welcome">
        <div>
          <span className="eyebrow">{dateLabel}</span>
          <h1>{greeting}{firstName ? `, ${firstName}` : ""} <span>✦</span></h1>
          <p>Live sales and stock activity from your store.</p>
        </div>
        <div className="welcome-actions">
          <button className="secondary-button" onClick={exportOrders} disabled={!sales.length}>
            <Icon name="download" size={16} /> Export sales
          </button>
          <button className="primary-button" onClick={() => onNavigate("Point of Sale")}>
            <Icon name="plus" size={17} /> New sale
          </button>
        </div>
      </div>
      {error && <div className="inline-error">{error} <button onClick={() => void loadDashboard()}>Retry</button></div>}
      <div className="metric-grid-v2">
        {metrics.map((metric) => <MetricCard key={metric.label} {...metric} />)}
      </div>
      <div className="dashboard-main-grid">
        <SalesChart points={revenuePoints} currentTotal={thisWeek} previousTotal={lastWeek} />
        <section className="panel-v2 quick-panel">
          <div className="section-heading"><div><h2>Quick actions</h2><p>Shortcuts to your daily tasks</p></div></div>
          <div className="quick-actions-grid">
            <button onClick={() => onNavigate("Point of Sale")}><span className="quick-icon quick-blue"><Icon name="cart" /></span><b>New sale</b><small>Open the register</small><Icon className="quick-arrow" name="arrow" size={15} /></button>
            <button onClick={() => onNavigate("Products")}><span className="quick-icon quick-violet"><Icon name="plus" /></span><b>Add product</b><small>Update your catalog</small><Icon className="quick-arrow" name="arrow" size={15} /></button>
            <button onClick={() => onNavigate("Inventory")}><span className="quick-icon quick-amber"><Icon name="warehouse" /></span><b>Manage stock</b><small>Review inventory</small><Icon className="quick-arrow" name="arrow" size={15} /></button>
            <button onClick={() => onNavigate("Sales")}><span className="quick-icon quick-green"><Icon name="receipt" /></span><b>View orders</b><small>Track recent sales</small><Icon className="quick-arrow" name="arrow" size={15} /></button>
          </div>
          <div className="daily-tip"><span><Icon name="sparkle" size={16} /></span><p><b>{loading ? "Refreshing" : "Sales this week"}</b> {currency(thisWeek)} recorded in the last seven days.</p></div>
        </section>
      </div>
      <div className="dashboard-lower-grid">
        <RecentOrders onViewAll={() => onNavigate("Sales")} sales={recentSales} todayCount={report?.today.transactions ?? 0} />
        <div className="inventory-stack">
          <BestSellers products={report?.bestSellingProducts || []} />
          <LowStockPanel onView={() => onNavigate("Inventory")} products={lowStock} />
        </div>
      </div>
      <footer className="dashboard-footer">
        <span><i /> {error ? "Unable to reach live store data" : "Live store data"}</span>
        <span>{updatedAt ? `Updated ${updatedAt.toLocaleTimeString()}` : "Waiting for API"} <Icon name="clock" size={13} /></span>
      </footer>
    </div>
  );
}
