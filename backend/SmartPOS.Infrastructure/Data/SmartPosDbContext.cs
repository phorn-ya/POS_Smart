using Microsoft.EntityFrameworkCore;

namespace SmartPOS.Infrastructure.Data;

public sealed class SmartPosDbContext(DbContextOptions<SmartPosDbContext> options) : DbContext(options)
{
    public DbSet<PersistentSale> Sales => Set<PersistentSale>();
    public DbSet<PersistentSaleLine> SaleLines => Set<PersistentSaleLine>();
    public DbSet<PersistentSaleRefund> SaleRefunds => Set<PersistentSaleRefund>();
    public DbSet<PersistentSaleRefundLine> SaleRefundLines => Set<PersistentSaleRefundLine>();
    public DbSet<PersistentPayment> Payments => Set<PersistentPayment>();
    public DbSet<PersistentPaymentTransaction> PaymentTransactions => Set<PersistentPaymentTransaction>();
    public DbSet<PersistentPaymentRefund> PaymentRefunds => Set<PersistentPaymentRefund>();
    public DbSet<PersistentInventoryBalance> InventoryBalances => Set<PersistentInventoryBalance>();
    public DbSet<PersistentInventoryMovement> InventoryMovements => Set<PersistentInventoryMovement>();
    public DbSet<PersistentStore> Stores => Set<PersistentStore>();
    public DbSet<PersistentTerminal> Terminals => Set<PersistentTerminal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PersistentSale>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentSale>().HasIndex(x => x.ReceiptNumber).IsUnique();
        modelBuilder.Entity<PersistentSaleLine>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentSaleRefund>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentSaleRefundLine>().HasKey(x => new { x.RefundId, x.ProductId });
        modelBuilder.Entity<PersistentPayment>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentPaymentTransaction>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentPaymentTransaction>().HasIndex(x => x.SaleId);
        modelBuilder.Entity<PersistentPaymentRefund>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentPaymentRefund>().HasOne<PersistentPaymentTransaction>()
            .WithMany(x => x.Refunds).HasForeignKey(x => x.PaymentId);
        modelBuilder.Entity<PersistentInventoryBalance>().HasKey(x => new { x.StoreId, x.ProductId });
        modelBuilder.Entity<PersistentInventoryMovement>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentStore>().HasKey(x => x.Id);
        modelBuilder.Entity<PersistentTerminal>().HasKey(x => x.Id);

        modelBuilder.Entity<PersistentSaleLine>()
            .HasOne<PersistentSale>().WithMany(x => x.Lines).HasForeignKey(x => x.SaleId);
        modelBuilder.Entity<PersistentSaleRefund>()
            .HasOne<PersistentSale>().WithMany(x => x.Refunds).HasForeignKey(x => x.SaleId);
        modelBuilder.Entity<PersistentSaleRefundLine>()
            .HasOne<PersistentSaleRefund>().WithMany(x => x.Lines).HasForeignKey(x => x.RefundId);
    }
}

public sealed class PersistentStore
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
}

public sealed class PersistentTerminal
{
    public string Id { get; set; } = string.Empty;
    public int StoreId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
}

public sealed class PersistentSale
{
    public string Id { get; set; } = string.Empty;
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTimeOffset CompletedAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string CashierName { get; set; } = "Unknown";
    public int StoreId { get; set; } = 1;
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = "Completed";
    public string? VoidReason { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public List<PersistentSaleLine> Lines { get; set; } = [];
    public List<PersistentSaleRefund> Refunds { get; set; } = [];
}

public sealed class PersistentSaleLine
{
    public int Id { get; set; }
    public string SaleId { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public sealed class PersistentSaleRefund
{
    public string Id { get; set; } = string.Empty;
    public string SaleId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string ProcessedBy { get; set; } = string.Empty;
    public DateTimeOffset RefundedAt { get; set; }
    public List<PersistentSaleRefundLine> Lines { get; set; } = [];
}

public sealed class PersistentSaleRefundLine
{
    public string RefundId { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public sealed class PersistentPayment
{
    public string Id { get; set; } = string.Empty;
    public string? SaleId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Completed";
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class PersistentPaymentTransaction
{
    public string Id { get; set; } = string.Empty;
    public string? SaleId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "Cash";
    public string Status { get; set; } = "Completed";
    public string? ProviderReference { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public List<PersistentPaymentRefund> Refunds { get; set; } = [];
}

public sealed class PersistentPaymentRefund
{
    public string Id { get; set; } = string.Empty;
    public string PaymentId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset RefundedAt { get; set; }
}

public sealed class PersistentInventoryBalance
{
    public int StoreId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public sealed class PersistentInventoryMovement
{
    public string Id { get; set; } = string.Empty;
    public int StoreId { get; set; }
    public int ProductId { get; set; }
    public string Type { get; set; } = string.Empty;
    public int QuantityChange { get; set; }
    public int QuantityAfter { get; set; }
    public int? RelatedStoreId { get; set; }
    public string? Reference { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
