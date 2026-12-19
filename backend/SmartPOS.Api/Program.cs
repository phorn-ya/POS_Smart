using SmartPOS.Application.Interfaces;
using SmartPOS.Application.Services;
using SmartPOS.Api.Authentication;
using SmartPOS.Infrastructure.Data;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var catalogFile = builder.Configuration["Catalog:File"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "catalog.json");
builder.Services.AddSingleton<JsonCatalogRepository>(_ => new JsonCatalogRepository(catalogFile));
builder.Services.AddSingleton<IProductRepository>(provider => provider.GetRequiredService<JsonCatalogRepository>());
builder.Services.AddSingleton<ICategoryRepository>(provider => provider.GetRequiredService<JsonCatalogRepository>());
builder.Services.AddSingleton<ICartRepository, InMemoryCartRepository>();
builder.Services.AddScoped<IPaymentRepository, EfPaymentRepository>();
builder.Services.AddSingleton<IReceiptReprintRepository, InMemoryReceiptReprintRepository>();
var authSessionFile = builder.Configuration["Auth:SessionFile"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "auth-sessions.json");
builder.Services.AddSingleton<IAuthRepository>(_ => new InMemoryAuthRepository(authSessionFile));
builder.Services.AddSingleton<IStoreRepository>(_ => new InMemoryStoreRepository(
    builder.Configuration["Stores:File"]));
builder.Services.AddSingleton<IHardwareRepository>(_ => new InMemoryHardwareRepository(
    builder.Configuration["Hardware:File"]));
builder.Services.AddSingleton<ISystemRepository>(_ => new InMemorySystemRepository(
    builder.Configuration["System:File"]));
builder.Services.AddDbContext<SmartPosDbContext>(options =>
{
    var provider = builder.Configuration["DB_PROVIDER"] ?? "SQLite";
    var connectionString = builder.Configuration.GetConnectionString("SmartPos")
        ?? "Data Source=smartpos.db";
    if (provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase))
        options.UseNpgsql(connectionString);
    else
        options.UseSqlite(connectionString);
});
builder.Services.AddScoped<IPosTransactionRepository, EfPosTransactionRepository>();
builder.Services.AddScoped<IInventoryRepository, EfInventoryRepository>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<BarcodeScannerService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<ReportingService>();
builder.Services.AddScoped<StoreService>();
builder.Services.AddScoped<HardwareService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<SalesService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, SmartPosAuthenticationHandler>("Bearer", null);
builder.Services.AddAuthorization();
builder.Services.AddScoped<ReceiptService>(provider =>
{
    var store = provider.GetRequiredService<IConfiguration>().GetSection("Store");
    return new ReceiptService(
        provider.GetRequiredService<IPosTransactionRepository>(),
        provider.GetRequiredService<IReceiptReprintRepository>(),
        new SmartPOS.Application.DTOs.StoreInfoDto(
            store["Name"] ?? "SmartPOS",
            store["Address"] ?? string.Empty,
            store["Phone"] ?? string.Empty));
});

var app = builder.Build();

var dbProvider = app.Configuration["DB_PROVIDER"] ?? "SQLite";
if (dbProvider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<SmartPosDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "PaymentTransactions" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_PaymentTransactions" PRIMARY KEY,
            "SaleId" TEXT NULL,
            "Amount" TEXT NOT NULL,
            "Method" TEXT NOT NULL,
            "Status" TEXT NOT NULL,
            "ProviderReference" TEXT NULL,
            "CreatedAt" TEXT NOT NULL,
            "CompletedAt" TEXT NULL
        );
        CREATE INDEX IF NOT EXISTS "IX_PaymentTransactions_SaleId" ON "PaymentTransactions" ("SaleId");
        CREATE TABLE IF NOT EXISTS "PaymentRefunds" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_PaymentRefunds" PRIMARY KEY,
            "PaymentId" TEXT NOT NULL,
            "Amount" TEXT NOT NULL,
            "Reason" TEXT NULL,
            "RefundedAt" TEXT NOT NULL,
            CONSTRAINT "FK_PaymentRefunds_PaymentTransactions_PaymentId"
                FOREIGN KEY ("PaymentId") REFERENCES "PaymentTransactions" ("Id") ON DELETE CASCADE
        );
        CREATE TABLE IF NOT EXISTS "InventoryMovements" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_InventoryMovements" PRIMARY KEY,
            "StoreId" INTEGER NOT NULL,
            "ProductId" INTEGER NOT NULL,
            "Type" TEXT NOT NULL,
            "QuantityChange" INTEGER NOT NULL,
            "QuantityAfter" INTEGER NOT NULL,
            "RelatedStoreId" INTEGER NULL,
            "Reference" TEXT NULL,
            "Note" TEXT NULL,
            "CreatedAt" TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS "SaleRefundLines" (
            "RefundId" TEXT NOT NULL,
            "ProductId" INTEGER NOT NULL,
            "Quantity" INTEGER NOT NULL,
            CONSTRAINT "PK_SaleRefundLines" PRIMARY KEY ("RefundId", "ProductId"),
            CONSTRAINT "FK_SaleRefundLines_SaleRefunds_RefundId"
                FOREIGN KEY ("RefundId") REFERENCES "SaleRefunds" ("Id") ON DELETE CASCADE
        );
        """);

    var legacyPayments = await db.Payments.AsNoTracking().ToListAsync();
    if (legacyPayments.Count > 0)
    {
        var knownPaymentIds = await db.PaymentTransactions.Select(payment => payment.Id).ToListAsync();
        var knownSaleIds = await db.PaymentTransactions.Where(payment => payment.SaleId != null)
            .Select(payment => payment.SaleId!).ToListAsync();
        var saleIds = legacyPayments.Where(payment => payment.SaleId != null)
            .Select(payment => payment.SaleId!).Distinct().ToList();
        var sales = await db.Sales.AsNoTracking().Where(sale => saleIds.Contains(sale.Id))
            .ToDictionaryAsync(sale => sale.Id);
        var migratedPayments = legacyPayments
            .Where(payment => !knownPaymentIds.Contains(payment.Id) &&
                (payment.SaleId == null || !knownSaleIds.Contains(payment.SaleId)))
            .Select(payment => new PersistentPaymentTransaction
            {
                Id = payment.Id,
                SaleId = payment.SaleId,
                Amount = payment.Amount,
                Method = payment.SaleId is not null && sales.TryGetValue(payment.SaleId, out var sale)
                    ? sale.PaymentMethod : "Cash",
                Status = payment.Status,
                CreatedAt = payment.UpdatedAt,
                CompletedAt = payment.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase)
                    ? payment.UpdatedAt : null
            }).ToList();
        if (migratedPayments.Count > 0)
        {
            db.PaymentTransactions.AddRange(migratedPayments);
            await db.SaveChangesAsync();
        }
    }
}

app.UseCors("Frontend");
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseExceptionHandler("/error");
app.Map("/error", () => Results.Problem("An unexpected error occurred."));
app.MapControllers();

app.Run();
