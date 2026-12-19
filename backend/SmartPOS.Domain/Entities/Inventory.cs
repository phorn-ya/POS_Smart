namespace SmartPOS.Domain.Entities;

public sealed record Store
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public bool Active { get; init; } = true;
}

public sealed record PosTerminal
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public int StoreId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public bool Active { get; init; } = true;
}

public sealed record InventoryBalance
{
    public int StoreId { get; init; }
    public int ProductId { get; init; }
    public int Quantity { get; init; }
    public int LowStockThreshold { get; init; }
}

public sealed record InventoryMovement
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public int StoreId { get; init; }
    public int ProductId { get; init; }
    public Enums.InventoryMovementType Type { get; init; }
    public int QuantityChange { get; init; }
    public int QuantityAfter { get; init; }
    public int? RelatedStoreId { get; init; }
    public string? Reference { get; init; }
    public string? Note { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
