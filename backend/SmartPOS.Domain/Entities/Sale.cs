namespace SmartPOS.Domain.Entities;

public sealed record Sale
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string ReceiptNumber { get; init; } = string.Empty;
    public DateTimeOffset CompletedAt { get; init; }
    public string PaymentMethod { get; init; } = string.Empty;
    public string CashierName { get; init; } = "Unknown";
    public int StoreId { get; init; } = 1;
    public decimal Subtotal { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal Total { get; init; }
    public List<SaleLine> Lines { get; init; } = [];
    public SaleStatus Status { get; init; } = SaleStatus.Completed;
    public string? VoidReason { get; init; }
    public DateTimeOffset? VoidedAt { get; init; }
    public List<SaleRefund> Refunds { get; init; } = [];
}

public enum SaleStatus
{
    Completed,
    Voided,
    Refunded,
    PartiallyRefunded
}

public sealed record SaleRefund
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string ProcessedBy { get; init; } = string.Empty;
    public DateTimeOffset RefundedAt { get; init; }
    public List<SaleRefundLine> Lines { get; init; } = [];
}

public sealed record SaleRefundLine
{
    public int ProductId { get; init; }
    public int Quantity { get; init; }
}

public sealed record SaleLine
{
    public int ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Barcode { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
}
