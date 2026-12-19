import Icon from "../Icon";

export type RecentSale = {
  id: string;
  receiptNumber: string;
  cashierName: string;
  completedAt: string;
  total: number;
  status: string;
};

export default function RecentOrders({
  onViewAll,
  sales,
  todayCount,
}: {
  onViewAll: () => void;
  sales: RecentSale[];
  todayCount: number;
}) {
  return (
    <section className="panel-v2 orders-panel">
      <div className="section-heading">
        <div>
          <h2>Recent orders</h2>
          <p>{todayCount} orders today</p>
        </div>
        <button className="link-button" onClick={onViewAll}>
          View all <Icon name="arrow" size={14} />
        </button>
      </div>
      <div className="table-scroll">
        <table className="orders-table">
          <thead>
            <tr>
              <th>ORDER</th>
              <th>CASHIER</th>
              <th>DATE</th>
              <th>AMOUNT</th>
              <th>STATUS</th>
            </tr>
          </thead>
          <tbody>
            {sales.map((order) => (
              <tr key={order.id}>
                <td className="order-id">{order.receiptNumber}</td>
                <td>
                  <div className="customer-cell">
                    <span className="customer-avatar avatar-blue">
                      {(order.cashierName || "?").slice(0, 2).toUpperCase()}
                    </span>
                    <span>
                      <b>{order.cashierName || "Unknown cashier"}</b>
                      <small>{order.status}</small>
                    </span>
                  </div>
                </td>
                <td className="order-date">{new Date(order.completedAt).toLocaleString()}</td>
                <td className="order-amount">{new Intl.NumberFormat(undefined, { style: "currency", currency: "USD" }).format(order.total)}</td>
                <td>
                  <span className={`order-status status-${order.status.toLowerCase() === "completed" ? "green" : "amber"}`}>
                    <i />
                    {order.status}
                  </span>
                </td>
              </tr>
            ))}
            {sales.length === 0 && <tr><td colSpan={5} className="empty-cell">No sales recorded yet.</td></tr>}
          </tbody>
        </table>
      </div>
    </section>
  );
}
