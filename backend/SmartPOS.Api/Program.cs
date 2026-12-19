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

var catalogFile = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "catalog.json");
builder.Services.AddSingleton<JsonCatalogRepository>(_ => new JsonCatalogRepository(catalogFile));
builder.Services.AddSingleton<IProductRepository>(provider => provider.GetRequiredService<JsonCatalogRepository>());
builder.Services.AddSingleton<ICategoryRepository>(provider => provider.GetRequiredService<JsonCatalogRepository>());
builder.Services.AddSingleton<ICartRepository, InMemoryCartRepository>();
builder.Services.AddSingleton<ISaleRepository, InMemorySaleRepository>();
builder.Services.AddSingleton<IPaymentRepository, InMemoryPaymentRepository>();
builder.Services.AddSingleton<IReceiptReprintRepository, InMemoryReceiptReprintRepository>();
builder.Services.AddSingleton<IAuthRepository, InMemoryAuthRepository>();
builder.Services.AddSingleton<IStoreRepository, InMemoryStoreRepository>();
builder.Services.AddSingleton<IHardwareRepository, InMemoryHardwareRepository>();
builder.Services.AddSingleton<ISystemRepository, InMemorySystemRepository>();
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
builder.Services.AddSingleton<IInventoryRepository>(provider =>
    new InMemoryInventoryRepository(provider.GetRequiredService<IProductRepository>()));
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
        provider.GetRequiredService<ISaleRepository>(),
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
}

app.UseCors("Frontend");
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseExceptionHandler("/error");
app.Map("/error", () => Results.Problem("An unexpected error occurred."));
app.MapControllers();

app.Run();
