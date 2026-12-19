namespace SmartPOS.Domain.Entities;

public sealed record ReceiptReprint
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string SaleId { get; init; } = string.Empty;
    public string ReceiptNumber { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string AuthorizedBy { get; init; } = string.Empty;
    public DateTimeOffset ReprintedAt { get; init; }
}
