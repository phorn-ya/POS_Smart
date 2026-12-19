using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class SalesService(ISaleRepository sales, IPosTransactionRepository transactions)
{
    public async Task<IReadOnlyCollection<SaleSummaryDto>> SearchAsync(string? receiptNumber, DateTimeOffset? from,
        DateTimeOffset? to, string? cashier, CancellationToken cancellationToken = default)
    {
        IEnumerable<Sale> query = await transactions.GetSalesAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(receiptNumber))
            query = query.Where(s => s.ReceiptNumber.Contains(receiptNumber.Trim(),
                StringComparison.OrdinalIgnoreCase));
        if (from.HasValue) query = query.Where(s => s.CompletedAt >= from.Value);
        if (to.HasValue) query = query.Where(s => s.CompletedAt <= to.Value);
        if (!string.IsNullOrWhiteSpace(cashier))
            query = query.Where(s => s.CashierName.Contains(cashier.Trim(),
                StringComparison.OrdinalIgnoreCase));
        return query.OrderByDescending(s => s.CompletedAt)
            .Select(s => new SaleSummaryDto(s.Id, s.ReceiptNumber, s.CompletedAt,
                s.PaymentMethod, s.CashierName, s.Total, s.Status)).ToList();
    }

    public async Task<SaleDetailDto> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        var sale = await transactions.GetSaleAsync(id, cancellationToken);
        return sale is null ? null! : ToDetail(sale);
    }

    public async Task<SaleOperationResult> VoidAsync(string id, VoidSaleRequest request, string processedBy,
        CancellationToken cancellationToken = default)
    {
        var sale = sales.Get(id);
        if (sale is null) return SaleOperationResult.NotFound();
        if (sale.Status == SaleStatus.Voided) return SaleOperationResult.Invalid("Sale is already voided");
        if (string.IsNullOrWhiteSpace(request.Reason)) return SaleOperationResult.Invalid("Reason is required");
        var updated = await transactions.VoidSaleAsync(id, request.Reason.Trim(), processedBy, cancellationToken);
        if (updated is null) return SaleOperationResult.Invalid("Sale could not be voided atomically");
        sales.Update(updated);
        return SaleOperationResult.Success(ToDetail(updated));
    }

    public async Task<SaleOperationResult> RefundAsync(string id, RefundSaleRequest request, string processedBy,
        CancellationToken cancellationToken = default)
    {
        var sale = sales.Get(id);
        if (sale is null) return SaleOperationResult.NotFound();
        if (sale.Status == SaleStatus.Voided) return SaleOperationResult.Invalid("Voided sales cannot be refunded");
        if (request.Amount <= 0 || string.IsNullOrWhiteSpace(request.Reason))
            return SaleOperationResult.Invalid("Refund amount and reason are required");

        var refunded = sale.Refunds.Sum(r => r.Amount);
        if (request.Amount > sale.Total - refunded)
            return SaleOperationResult.Invalid("Refund amount exceeds refundable balance");

        var lines = request.Lines?.Select(l => new SaleRefundLine
        {
            ProductId = l.ProductId,
            Quantity = l.Quantity
        }).ToList() ?? [];
        if (lines.Any(l => l.Quantity <= 0)) return SaleOperationResult.Invalid("Refund quantities must be positive");

        var updated = await transactions.RefundSaleAsync(id, request.Amount, request.Reason.Trim(),
            processedBy, lines, cancellationToken);
        if (updated is null) return SaleOperationResult.Invalid("Sale could not be refunded atomically");
        sales.Update(updated);
        return SaleOperationResult.Success(ToDetail(updated));
    }

    private static SaleDetailDto ToDetail(Sale sale) => new(
        sale.Id, sale.ReceiptNumber, sale.CompletedAt, sale.PaymentMethod, sale.CashierName,
        sale.Subtotal, sale.DiscountAmount, sale.TaxAmount, sale.Total, sale.Status, sale.VoidReason,
        sale.Lines.Select(l => new ReceiptLineDto(l.ProductId, l.Name, l.Barcode, l.UnitPrice,
            l.Quantity, l.UnitPrice * l.Quantity)).ToList(),
        sale.Refunds.Select(r => new SaleRefundDto(r.Id, r.Amount, r.Reason, r.ProcessedBy,
            r.RefundedAt, r.Lines)).ToList());
}

public sealed record SaleOperationResult(string Status, SaleDetailDto? Sale = null, string? Message = null)
{
    public static SaleOperationResult Success(SaleDetailDto sale) => new("success", sale);
    public static SaleOperationResult Invalid(string message) => new("invalid", Message: message);
    public static SaleOperationResult NotFound() => new("not_found", Message: "Sale not found");
}
