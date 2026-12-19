namespace SmartPOS.Application.DTOs;

public sealed record BarcodeScanRequest(string Barcode);

public sealed record CartItemDto(int ProductId, string Name, string Barcode, decimal Price, int Quantity);

public sealed record ShoppingCartDto(string Id, IReadOnlyCollection<CartItemDto> Items, decimal Total);

public sealed record SetCartQuantityRequest(int Quantity);

public sealed record CompleteSaleRequest(string PaymentMethod, decimal DiscountAmount = 0,
    decimal DiscountPercent = 0, decimal TaxPercent = 0, string? CashierName = null, int StoreId = 1);

public sealed record ReceiptLineDto(int ProductId, string Name, string Barcode, decimal UnitPrice,
    int Quantity, decimal LineTotal);

public sealed record ReceiptDto(string SaleId, string ReceiptNumber, DateTimeOffset CompletedAt,
    string PaymentMethod, string CashierName, IReadOnlyCollection<ReceiptLineDto> Items, decimal Subtotal,
    decimal DiscountAmount, decimal TaxAmount, decimal Total);
