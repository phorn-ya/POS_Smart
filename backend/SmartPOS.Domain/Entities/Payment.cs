using SmartPOS.Domain.Enums;

namespace SmartPOS.Domain.Entities;

public sealed record Payment
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string? SaleId { get; init; }
    public decimal Amount { get; init; }
    public PaymentMethod Method { get; init; }
    public PaymentStatus Status { get; init; }
    public string? ProviderReference { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; init; }
    public List<PaymentRefund> Refunds { get; init; } = [];
}

public sealed record PaymentRefund
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public decimal Amount { get; init; }
    public string? Reason { get; init; }
    public DateTimeOffset RefundedAt { get; init; }
}
