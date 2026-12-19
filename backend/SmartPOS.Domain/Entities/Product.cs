namespace SmartPOS.Domain.Entities;

public sealed record Product
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Barcode { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public int? CategoryId { get; init; }
    public string? ImageUrl { get; init; }
    public bool Active { get; init; } = true;
}
