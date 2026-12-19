# SmartPOS starter (C# + React)

This is a **runnable barcode-to-cart prototype**, plus placeholders for the planned modules. It is **not** a complete retail POS. Product data is in memory; checkout does not charge customers or change inventory.

## Requirements
- .NET 10 SDK
- Node.js 20.19+ or 22.12+
- Docker Engine with Docker Compose

## Run with Docker Compose
Create `.env` from the example:

```powershell
Copy-Item .env.example .env
docker compose up -d --build
docker compose ps
```

Open the frontend at http://localhost:8081. The frontend serves the built app and proxies `/api` requests to the backend container. The API is also available locally at http://localhost:5000; it binds to loopback only. Docker uses SQLite for the EF Core tables and stores its database in the persistent `smartpos_api_data` volume. Change `FRONTEND_PORT` or `API_PORT` in `.env` if needed.

Stop the containers with `docker compose down`. To also delete the SQLite database volume and its data, use `docker compose down -v`.

## Run backend (terminal 1)
```powershell
cd backend/SmartPOS.Api
dotnet run --urls http://localhost:5000
```
Test: http://localhost:5000/api/products/barcode/10001

## Run frontend (terminal 2)
```powershell
cd frontend
npm install
npm run dev
```
Open http://localhost:5173 and type `10001` then Enter. A USB HID keyboard-mode barcode scanner should also work when the input has focus and the scanner is configured to send Enter.

## Planned modules
Authentication/roles; products/categories/barcodes; POS cart/checkout; SQL Server inventory and stock movements; payments; receipts and print bridge; sales/returns; reporting; stores/registers; hardware inventory; settings/audit.

## Implementation order
1. EF Core + SQL Server, product/category CRUD and barcode uniqueness.
2. ASP.NET Core Identity and role-based authorization.
3. Inventory per store, stock movement ledger, atomic conditional SQL deduction, idempotent checkout.
4. React management pages and real checkout integration.
5. Receipt printing and approved payment-provider integration.
6. Concurrency tests, backup/restore, security, and deployment.

**Safety:** Never trust client prices or stock. The backend must validate and atomically commit sales and inventory changes. Payment provider integrations require certified SDK/API and reconciliation.
