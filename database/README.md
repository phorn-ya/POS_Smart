# SmartPOS database schema

`init/001-smartpos.sql` is the planned PostgreSQL schema. The current Docker Compose deployment uses SQLite for the EF Core tables because the application's EF model has not yet been migrated to this PostgreSQL schema.

## Docker runtime database

Docker Compose creates the SQLite database automatically and persists it in the `smartpos_api_data` volume. It is not exposed as a host port. See the root README for startup instructions. To remove the SQLite database and all its data:

```powershell
docker compose down -v
```

## Planned PostgreSQL schema

The SQL schema below is not currently used by the Compose runtime. Once the EF model and repositories are migrated to PostgreSQL, this schema can be applied to a PostgreSQL database.

## Relationship summary

- `users.role_id -> roles.id`
- `users.primary_store_id -> stores.id`
- `registers.store_id -> stores.id`
- `categories.parent_id -> categories.id`
- `products.category_id -> categories.id`
- `products.supplier_id -> suppliers.id`
- `product_barcodes.product_id -> products.id`
- `inventory(store_id, product_id) -> stores.id, products.id`
- `stock_movements.store_id/product_id/user_id -> stores/products/users`
- `sales.store_id/register_id/cashier_id -> stores/registers/users`
- `sale_items.sale_id/product_id -> sales/products`
- `payments.sale_id -> sales`
- `refunds.sale_id/payment_id/processed_by -> sales/payments/users`
- `devices.store_id/register_id -> stores/registers`
- `audit_logs.actor_user_id/store_id -> users/stores`

The current application's EF Core/POS repositories still need a full provider/model migration before every application endpoint can operate directly against PostgreSQL. Existing EF transaction entities use the current CLR names rather than this snake-case schema.
