import Icon from "../Icon";

export type BestSeller = { productId: number; productName: string; quantitySold: number; revenue: number };
export type LowStockProduct = { storeId: number; storeName: string; productId: number; productName: string; quantity: number; lowStockThreshold: number };

export function BestSellers({ products }: { products: BestSeller[] }) {
  return (
    <section className="panel-v2 inventory-panel">
      <div className="section-heading">
        <div>
          <h2>Top selling products</h2>
          <p>Best performers this month</p>
        </div>
        <button className="icon-button subtle" aria-label="More options">
          <Icon name="more" />
        </button>
      </div>
      <div className="seller-list">
        {products.map((product, index) => (
          <div className="seller-row" key={product.productId}>
            <span className="seller-rank">0{index + 1}</span>
            <span className={`product-thumb shade-${index % 4}`}>
              {product.productName.slice(0, 1).toUpperCase()}
            </span>
            <span className="seller-info">
              <b>{product.productName}</b>
              <small>Product #{product.productId}</small>
            </span>
            <span className="seller-sales">
              <b>{new Intl.NumberFormat(undefined, { style: "currency", currency: "USD" }).format(product.revenue)}</b>
              <small>{product.quantitySold} sold</small>
            </span>
          </div>
        ))}
        {products.length === 0 && <p className="empty-message">No sales data for this month yet.</p>}
      </div>
      <button className="panel-footer-link">
        View product report <Icon name="arrow" size={14} />
      </button>
    </section>
  );
}

export function LowStockPanel({ onView, products }: { onView: () => void; products: LowStockProduct[] }) {
  return (
    <section className="panel-v2 inventory-panel">
      <div className="section-heading">
        <div>
          <h2>
            Low stock alerts <span className="count-badge">{new Set(products.map((product) => product.productId)).size}</span>
          </h2>
          <p>Products that need restocking</p>
        </div>
        <button className="link-button" onClick={onView}>
          View all <Icon name="arrow" size={14} />
        </button>
      </div>
      <div className="stock-list">
        {products.slice(0, 4).map((product, index) => (
          <div className="stock-list-row" key={`${product.storeId}-${product.productId}`}>
            <span className={`product-thumb small shade-${index % 4}`}>
              {product.productName.slice(0, 1).toUpperCase()}
            </span>
            <span className="seller-info">
              <b>{product.productName}</b>
              <small>{product.storeName}</small>
            </span>
            <span className="stock-level">
              <b>{product.quantity}</b>
              <small>left</small>
            </span>
            <span className="stock-meter">
              <i style={{ width: `${Math.min(100, (product.quantity / Math.max(product.lowStockThreshold, 1)) * 100)}%` }} />
            </span>
          </div>
        ))}
        {products.length === 0 && <p className="empty-message">No products are below their reorder level.</p>}
      </div>
      <button className="restock-button" onClick={onView}>
        <Icon name="plus" size={15} /> Manage inventory
      </button>
    </section>
  );
}
