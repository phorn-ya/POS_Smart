CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE roles (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(50) NOT NULL UNIQUE,
    permissions JSONB NOT NULL DEFAULT '{}'::jsonb,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE stores (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(150) NOT NULL,
    address VARCHAR(500),
    phone VARCHAR(30),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    role_id UUID NOT NULL REFERENCES roles(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    primary_store_id UUID REFERENCES stores(id) ON UPDATE CASCADE ON DELETE SET NULL,
    username VARCHAR(100) NOT NULL UNIQUE,
    display_name VARCHAR(150) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE registers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    store_id UUID NOT NULL REFERENCES stores(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    name VARCHAR(100) NOT NULL,
    code VARCHAR(50) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (store_id, code)
);

CREATE TABLE categories (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    parent_id UUID REFERENCES categories(id) ON UPDATE CASCADE ON DELETE SET NULL,
    name VARCHAR(150) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (parent_id, name)
);

CREATE TABLE suppliers (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(150) NOT NULL,
    contact_name VARCHAR(150),
    phone VARCHAR(30),
    email VARCHAR(255),
    address VARCHAR(500),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE products (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    category_id UUID REFERENCES categories(id) ON UPDATE CASCADE ON DELETE SET NULL,
    supplier_id UUID REFERENCES suppliers(id) ON UPDATE CASCADE ON DELETE SET NULL,
    name VARCHAR(200) NOT NULL,
    description TEXT,
    selling_price NUMERIC(18,4) NOT NULL CHECK (selling_price >= 0),
    cost_price NUMERIC(18,4) CHECK (cost_price >= 0),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE product_barcodes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    product_id UUID NOT NULL REFERENCES products(id) ON UPDATE CASCADE ON DELETE CASCADE,
    barcode VARCHAR(100) NOT NULL UNIQUE,
    is_primary BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE UNIQUE INDEX ux_product_barcodes_one_primary
    ON product_barcodes(product_id) WHERE is_primary;

CREATE TABLE inventory (
    store_id UUID NOT NULL REFERENCES stores(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    product_id UUID NOT NULL REFERENCES products(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    quantity INTEGER NOT NULL DEFAULT 0 CHECK (quantity >= 0),
    reorder_level INTEGER NOT NULL DEFAULT 0 CHECK (reorder_level >= 0),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (store_id, product_id)
);

CREATE TABLE stock_movements (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    store_id UUID NOT NULL REFERENCES stores(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    product_id UUID NOT NULL REFERENCES products(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    user_id UUID REFERENCES users(id) ON UPDATE CASCADE ON DELETE SET NULL,
    type VARCHAR(30) NOT NULL,
    quantity_change INTEGER NOT NULL,
    quantity_after INTEGER NOT NULL CHECK (quantity_after >= 0),
    reference VARCHAR(100),
    note TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE sales (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    receipt_number VARCHAR(100) NOT NULL UNIQUE,
    store_id UUID NOT NULL REFERENCES stores(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    register_id UUID REFERENCES registers(id) ON UPDATE CASCADE ON DELETE SET NULL,
    cashier_id UUID REFERENCES users(id) ON UPDATE CASCADE ON DELETE SET NULL,
    status VARCHAR(30) NOT NULL DEFAULT 'Completed',
    subtotal NUMERIC(18,4) NOT NULL CHECK (subtotal >= 0),
    discount_amount NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (discount_amount >= 0),
    tax_amount NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (tax_amount >= 0),
    total NUMERIC(18,4) NOT NULL CHECK (total >= 0),
    void_reason TEXT,
    voided_at TIMESTAMPTZ,
    completed_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE sale_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    sale_id UUID NOT NULL REFERENCES sales(id) ON UPDATE CASCADE ON DELETE CASCADE,
    product_id UUID NOT NULL REFERENCES products(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    quantity INTEGER NOT NULL CHECK (quantity > 0),
    unit_price NUMERIC(18,4) NOT NULL CHECK (unit_price >= 0),
    line_discount NUMERIC(18,4) NOT NULL DEFAULT 0 CHECK (line_discount >= 0),
    line_total NUMERIC(18,4) NOT NULL CHECK (line_total >= 0)
);

CREATE TABLE payments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    sale_id UUID NOT NULL REFERENCES sales(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    method VARCHAR(30) NOT NULL,
    status VARCHAR(30) NOT NULL,
    amount NUMERIC(18,4) NOT NULL CHECK (amount > 0),
    provider_reference VARCHAR(255),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    completed_at TIMESTAMPTZ
);

CREATE TABLE refunds (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    sale_id UUID NOT NULL REFERENCES sales(id) ON UPDATE CASCADE ON DELETE RESTRICT,
    payment_id UUID REFERENCES payments(id) ON UPDATE CASCADE ON DELETE SET NULL,
    processed_by UUID REFERENCES users(id) ON UPDATE CASCADE ON DELETE SET NULL,
    amount NUMERIC(18,4) NOT NULL CHECK (amount > 0),
    reason TEXT,
    refunded_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE devices (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    store_id UUID REFERENCES stores(id) ON UPDATE CASCADE ON DELETE SET NULL,
    register_id UUID REFERENCES registers(id) ON UPDATE CASCADE ON DELETE SET NULL,
    type VARCHAR(50) NOT NULL,
    name VARCHAR(150) NOT NULL,
    serial_number VARCHAR(150) UNIQUE,
    manufacturer VARCHAR(150),
    model VARCHAR(150),
    purchase_date DATE,
    warranty_expires_at DATE,
    status VARCHAR(30) NOT NULL DEFAULT 'Active',
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE audit_logs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_user_id UUID REFERENCES users(id) ON UPDATE CASCADE ON DELETE SET NULL,
    store_id UUID REFERENCES stores(id) ON UPDATE CASCADE ON DELETE SET NULL,
    action VARCHAR(100) NOT NULL,
    entity_type VARCHAR(100),
    entity_id VARCHAR(100),
    detail JSONB,
    ip_address INET,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX ix_users_role ON users(role_id);
CREATE INDEX ix_users_store ON users(primary_store_id);
CREATE INDEX ix_inventory_product ON inventory(product_id);
CREATE INDEX ix_stock_movements_store_product ON stock_movements(store_id, product_id, created_at DESC);
CREATE INDEX ix_sales_store_completed ON sales(store_id, completed_at DESC);
CREATE INDEX ix_sales_cashier_completed ON sales(cashier_id, completed_at DESC);
CREATE INDEX ix_sale_items_sale ON sale_items(sale_id);
CREATE INDEX ix_payments_sale ON payments(sale_id);
CREATE INDEX ix_refunds_sale ON refunds(sale_id);
CREATE INDEX ix_audit_logs_created ON audit_logs(created_at DESC);
CREATE INDEX ix_audit_logs_actor ON audit_logs(actor_user_id);

INSERT INTO roles(name, permissions) VALUES
    ('Admin', '{"*": true}'::jsonb),
    ('Manager', '{"products": true, "inventory": true, "reports": true, "refunds": true}'::jsonb),
    ('Cashier', '{"sales": true, "checkout": true}'::jsonb),
    ('Inventory Staff', '{"products": true, "inventory": true}'::jsonb);

INSERT INTO stores(name, address, is_active) VALUES
    ('Main Store', 'Cambodia', TRUE),
    ('Branch Store', '', TRUE);
