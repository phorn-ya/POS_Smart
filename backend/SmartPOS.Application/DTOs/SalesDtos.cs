using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.DTOs;

public sealed record SaleSummaryDto(string Id, string ReceiptNumber, DateTimeOffset CompletedAt,
    string PaymentMethod, string CashierName, decimal Total, SaleStatus Status);

public sealed record SaleDetailDto(string Id, string ReceiptNumber, DateTimeOffset CompletedAt,
    string PaymentMethod, string CashierName, decimal Subtotal, decimal DiscountAmount,
    decimal TaxAmount, decimal Total, SaleStatus Status, string? VoidReason,
    IReadOnlyCollection<ReceiptLineDto> Items, IReadOnlyCollection<SaleRefundDto> Refunds);

public sealed record SaleRefundDto(string Id, decimal Amount, string Reason, string ProcessedBy,
    DateTimeOffset RefundedAt, IReadOnlyCollection<SaleRefundLine> Lines);

public sealed record VoidSaleRequest(string Reason);

public sealed record RefundSaleRequest(decimal Amount, string Reason,
    IReadOnlyCollection<SaleRefundLineRequest>? Lines = null);

public sealed record SaleRefundLineRequest(int ProductId, int Quantity);
