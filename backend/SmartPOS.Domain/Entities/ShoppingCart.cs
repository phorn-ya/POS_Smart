namespace SmartPOS.Domain.Entities;

public sealed record ShoppingCart
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public List<CartItem> Items { get; init; } = [];
}

public sealed record CartItem
{
    public int ProductId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Barcode { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Quantity { get; init; }
}
