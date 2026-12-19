using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.DTOs;

public sealed record CreatePaymentRequest(decimal Amount, PaymentMethod Method, string? SaleId);

public sealed record CompletePaymentRequest(string? ProviderReference);

public sealed record RefundPaymentRequest(decimal Amount, string? Reason);

public sealed record PaymentRefundDto(string Id, decimal Amount, string? Reason, DateTimeOffset RefundedAt);

public sealed record PaymentDto(string Id, string? SaleId, decimal Amount, PaymentMethod Method,
    PaymentStatus Status, string? ProviderReference, DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt, decimal RefundedAmount, IReadOnlyCollection<PaymentRefundDto> Refunds);
