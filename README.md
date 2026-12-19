# SmartPOS

SmartPOS is a retail operations dashboard and point-of-sale application built with React, ASP.NET Core, and Entity Framework Core.

## Run with Docker Compose

Create `.env` from the example, then start the app:

```powershell
Copy-Item .env.example .env
docker compose up -d --build
```

Open the app at http://localhost:8081. The API is available at http://localhost:5000. The API listens on loopback by default; set `API_PORT` and `FRONTEND_PORT` in `.env` to change the host ports.

The default development account is `admin` / `admin123`. Change its password before using the app with real business data.

The named Docker volume `smartpos_api_data` stores the SQLite database, product catalog, user accounts and sessions, stores, hardware, and system settings. `docker compose down` keeps this data. `docker compose down -v` removes it.

## Run locally

Run the API from `backend/SmartPOS.Api`:

```powershell
dotnet run --urls http://localhost:5000
```

Run the frontend from `frontend`:

```powershell
npm install
npm run dev
```

The development frontend is at http://localhost:5173.

## Backend modules

- Authentication, role-based access, and persistent user accounts
- Product and category catalog
- Barcode carts, checkout, sales, receipts, and refunds
- Per-store inventory balances and movement history
- Persistent payments, stores, POS terminals, and hardware records
- Reporting and system settings, permissions, audit history, and backup configuration

Checkout atomically records the sale, payment, and stock deduction in SQLite. Card and mobile methods are recorded as application payment methods; no external payment processor is connected. The backup endpoint records a backup request but does not copy the database to an external destination.
