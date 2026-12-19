using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.DTOs;

public sealed record InventoryBalanceDto(int StoreId, string StoreName, int ProductId,
    string ProductName, int Quantity, int LowStockThreshold, bool LowStock);

public sealed record InventoryChangeRequest(int StoreId, int ProductId, int Quantity,
    string? Reference, string? Note);

public sealed record InventoryAdjustmentRequest(int StoreId, int ProductId, int NewQuantity,
    string? Reference, string? Note);

public sealed record InventoryTransferRequest(int FromStoreId, int ToStoreId, int ProductId,
    int Quantity, string? Reference, string? Note);

public sealed record InventoryMovementDto(string Id, int StoreId, int ProductId,
    InventoryMovementType Type, int QuantityChange, int QuantityAfter,
    int? RelatedStoreId, string? Reference, string? Note, DateTimeOffset CreatedAt);
