using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class CheckoutService(ICartRepository carts, IProductRepository products, ISaleRepository sales,
    IPosTransactionRepository transactions)
{
    private static readonly HashSet<string> PaymentMethods = new(StringComparer.OrdinalIgnoreCase)
        { "Cash", "Card", "Mobile", "Other" };

    public async Task<CheckoutResult> CompleteAsync(string cartId, CompleteSaleRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!PaymentMethods.Contains(request.PaymentMethod))
            return CheckoutResult.Invalid("Payment method must be Cash, Card, Mobile, or Other");
        if (request.DiscountAmount < 0 || request.DiscountPercent < 0 || request.DiscountPercent > 100 ||
            request.TaxPercent < 0 || request.TaxPercent > 100)
            return CheckoutResult.Invalid("Invalid discount or tax percentage");

        var cart = carts.Get(cartId);
        if (cart is null) return CheckoutResult.NotFound();
        if (cart.Items.Count == 0) return CheckoutResult.Invalid("Cart is empty");

        var subtotal = cart.Items.Sum(i => i.Price * i.Quantity);
        var percentDiscount = subtotal * request.DiscountPercent / 100;
        var discount = request.DiscountAmount + percentDiscount;
        if (discount > subtotal) return CheckoutResult.Invalid("Discount cannot exceed subtotal");
        var discountedSubtotal = subtotal - discount;
        var tax = discountedSubtotal * request.TaxPercent / 100;

        foreach (var item in cart.Items)
        {
            var product = await products.GetByIdAsync(item.ProductId, cancellationToken);
            if (product is null) return CheckoutResult.Invalid($"Product {item.ProductId} no longer exists");
            if (!product.Active) return CheckoutResult.Invalid($"{product.Name} is inactive");
            if (item.Quantity > product.Stock) return CheckoutResult.Invalid($"Insufficient stock for {product.Name}");
        }

        var sale = new Sale
        {
            ReceiptNumber = $"SP-{DateTimeOffset.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}",
            CompletedAt = DateTimeOffset.UtcNow,
            PaymentMethod = request.PaymentMethod,
            CashierName = string.IsNullOrWhiteSpace(request.CashierName) ? "Unknown" : request.CashierName.Trim(),
            StoreId = request.StoreId,
            Subtotal = subtotal,
            DiscountAmount = discount,
            TaxAmount = tax,
            Total = discountedSubtotal + tax,
            Lines = cart.Items.Select(i => new SaleLine
            {
                ProductId = i.ProductId,
                Name = i.Name,
                Barcode = i.Barcode,
                UnitPrice = i.Price,
                Quantity = i.Quantity
            }).ToList()
        };
        if (!await transactions.RecordSaleAsync(sale, cancellationToken))
            return CheckoutResult.Invalid("Sale could not be recorded atomically");
        sales.Add(sale);
        carts.Delete(cartId);
        return CheckoutResult.Success(ToReceipt(sale));
    }

    public ReceiptDto? GetReceipt(string saleId)
    {
        var sale = sales.Get(saleId);
        return sale is null ? null : ToReceipt(sale);
    }

    public bool Cancel(string cartId) => carts.Delete(cartId);

    private static ReceiptDto ToReceipt(Sale sale) => new(
        sale.Id,
        sale.ReceiptNumber,
        sale.CompletedAt,
        sale.PaymentMethod,
        sale.CashierName,
        sale.Lines.Select(l => new ReceiptLineDto(l.ProductId, l.Name, l.Barcode, l.UnitPrice,
            l.Quantity, l.UnitPrice * l.Quantity)).ToList(),
        sale.Subtotal,
        sale.DiscountAmount,
        sale.TaxAmount,
        sale.Total);
}

public sealed record CheckoutResult(string Status, ReceiptDto? Receipt = null, string? Message = null)
{
    public static CheckoutResult Success(ReceiptDto receipt) => new("success", receipt);
    public static CheckoutResult Invalid(string message) => new("invalid", Message: message);
    public static CheckoutResult NotFound() => new("not_found", Message: "Cart not found");
}
