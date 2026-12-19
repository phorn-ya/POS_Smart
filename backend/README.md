# Backend modules to implement

Current executable starter: `SmartPOS.Api` with demo product lookup and health check.

Recommended growth structure:
- `SmartPOS.Domain/Entities/`: Product, Category, Store, Inventory, StockMovement, Sale, SaleItem, Payment, User, Device
- `SmartPOS.Application/DTOs/`, `Services/`, `Interfaces/`, `Validators/`
- `SmartPOS.Infrastructure/Data/`, `Configurations/`, `Repositories/`, `Integrations/`
- `SmartPOS.Tests/`: checkout concurrency, idempotency, inventory movement tests

Add projects with `dotnet new classlib` and `dotnet new xunit` when ready. Use EF Core SQL Server for persistence. Protect endpoints with authentication and roles.
