using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.Services;

public sealed class InventoryService(IInventoryRepository inventory, IProductRepository products)
{
    public IReadOnlyCollection<InventoryBalanceDto> GetBalances(int? storeId = null, int? productId = null)
    {
        var stores = inventory.GetStores().ToDictionary(s => s.Id);
        var balances = inventory.GetBalances(storeId, productId);
        var result = new List<InventoryBalanceDto>();
        foreach (var balance in balances)
        {
            var product = products.GetByIdAsync(balance.ProductId).GetAwaiter().GetResult();
            if (product is null || !stores.TryGetValue(balance.StoreId, out var store)) continue;
            result.Add(new InventoryBalanceDto(balance.StoreId, store.Name, balance.ProductId,
                product.Name, balance.Quantity, balance.LowStockThreshold,
                balance.Quantity <= balance.LowStockThreshold));
        }
        return result;
    }

    public IReadOnlyCollection<InventoryMovementDto> GetMovements(int? storeId = null, int? productId = null)
        => inventory.GetMovements(storeId, productId).OrderByDescending(m => m.CreatedAt)
            .Select(ToMovementDto).ToList();

    public InventoryOperationResult StockIn(InventoryChangeRequest request)
        => request.Quantity <= 0
            ? InventoryOperationResult.Invalid("Quantity must be positive")
            : ApplyChange(request.StoreId, request.ProductId, request.Quantity, InventoryMovementType.StockIn,
                request.Reference, request.Note);

    public InventoryOperationResult StockOut(InventoryChangeRequest request)
        => request.Quantity <= 0
            ? InventoryOperationResult.Invalid("Quantity must be positive")
            : ApplyChange(request.StoreId, request.ProductId, -request.Quantity, InventoryMovementType.StockOut,
                request.Reference, request.Note);

    public InventoryOperationResult Adjust(InventoryAdjustmentRequest request)
    {
        if (request.NewQuantity < 0) return InventoryOperationResult.Invalid("Quantity cannot be negative");
        var balance = inventory.GetBalance(request.StoreId, request.ProductId);
        if (balance is null) return InventoryOperationResult.NotFound();
        var delta = request.NewQuantity - balance.Quantity;
        return ApplyChange(request.StoreId, request.ProductId, delta, InventoryMovementType.Adjustment,
            request.Reference, request.Note);
    }

    public InventoryOperationResult Transfer(InventoryTransferRequest request)
    {
        if (request.Quantity <= 0) return InventoryOperationResult.Invalid("Quantity must be positive");
        if (request.FromStoreId == request.ToStoreId) return InventoryOperationResult.Invalid("Stores must differ");
        var source = inventory.GetBalance(request.FromStoreId, request.ProductId);
        var destination = inventory.GetBalance(request.ToStoreId, request.ProductId);
        if (source is null || destination is null) return InventoryOperationResult.NotFound();
        if (source.Quantity < request.Quantity) return InventoryOperationResult.Invalid("Insufficient stock");

        var now = DateTimeOffset.UtcNow;
        inventory.CommitChanges([
            source with { Quantity = source.Quantity - request.Quantity },
            destination with { Quantity = destination.Quantity + request.Quantity }
        ], [new InventoryMovement
        {
            StoreId = source.StoreId,
            ProductId = request.ProductId,
            Type = InventoryMovementType.TransferOut,
            QuantityChange = -request.Quantity,
            QuantityAfter = source.Quantity - request.Quantity,
            RelatedStoreId = request.ToStoreId,
            Reference = request.Reference,
            Note = request.Note,
            CreatedAt = now
        }, new InventoryMovement
        {
            StoreId = destination.StoreId,
            ProductId = request.ProductId,
            Type = InventoryMovementType.TransferIn,
            QuantityChange = request.Quantity,
            QuantityAfter = destination.Quantity + request.Quantity,
            RelatedStoreId = request.FromStoreId,
            Reference = request.Reference,
            Note = request.Note,
            CreatedAt = now
        }]);
        return InventoryOperationResult.Success();
    }

    private InventoryOperationResult ApplyChange(int storeId, int productId, int quantityChange,
        InventoryMovementType type, string? reference, string? note)
    {
        if (quantityChange == 0) return InventoryOperationResult.Invalid("Quantity cannot be zero");
        var balance = inventory.GetBalance(storeId, productId);
        if (balance is null) return InventoryOperationResult.NotFound();
        var quantityAfter = balance.Quantity + quantityChange;
        if (quantityAfter < 0) return InventoryOperationResult.Invalid("Insufficient stock");
        inventory.CommitChanges([balance with { Quantity = quantityAfter }], [new InventoryMovement
        {
            StoreId = storeId,
            ProductId = productId,
            Type = type,
            QuantityChange = quantityChange,
            QuantityAfter = quantityAfter,
            Reference = reference,
            Note = note,
            CreatedAt = DateTimeOffset.UtcNow
        }]);
        return InventoryOperationResult.Success();
    }

    private static InventoryMovementDto ToMovementDto(InventoryMovement movement) =>
        new(movement.Id, movement.StoreId, movement.ProductId, movement.Type,
            movement.QuantityChange, movement.QuantityAfter, movement.RelatedStoreId,
            movement.Reference, movement.Note, movement.CreatedAt);
}

public sealed record InventoryOperationResult(string Status, string? Message = null)
{
    public static InventoryOperationResult Success() => new("success");
    public static InventoryOperationResult Invalid(string message) => new("invalid", message);
    public static InventoryOperationResult NotFound() => new("not_found", "Store or product balance not found");
}
