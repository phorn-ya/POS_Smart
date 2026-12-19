# SmartPOS API

The API is an ASP.NET Core application using the Domain, Application, and Infrastructure projects. It uses EF Core with SQLite by default and can use PostgreSQL by setting `DB_PROVIDER=PostgreSQL` and `ConnectionStrings__SmartPos`.

## Local run

From this directory:

```powershell
dotnet run --project SmartPOS.Api --urls http://localhost:5000
```

The seeded development login is `admin` / `admin123`. The session token is returned by `POST /api/auth/login` and is sent as a bearer token. Administration routes require the appropriate role.

## Persistence

Docker Compose stores the SQLite database in `/data/smartpos.db` and JSON-backed catalog, users, sessions, stores, hardware, and system state under `/data`. Configure the corresponding `Catalog:File`, `Auth:SessionFile`, `Stores:File`, `Hardware:File`, and `System:File` values when deploying outside Docker.

Checkout commits the sale, payment transaction, inventory balances, and movement records in a database transaction. Existing legacy payment rows are imported into the payment transaction table on SQLite startup.

Payment methods are stored by this application; payment-provider authorization and settlement are not integrated. The backup API stores backup configuration and audit requests, while physical backup scheduling and verification must be supplied by deployment infrastructure.
