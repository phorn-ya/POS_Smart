using Microsoft.EntityFrameworkCore;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Infrastructure.Data;

public sealed class EfInventoryRepository(SmartPosDbContext db, IProductRepository products,
    IStoreRepository stores) : IInventoryRepository
{
    private const int DefaultLowStockThreshold = 10;

    public IReadOnlyCollection<Store> GetStores()
    {
        return stores.GetStores();
    }

    public IReadOnlyCollection<InventoryBalance> GetBalances(int? storeId, int? productId)
    {
        EnsureBalances(productId);
        var query = db.InventoryBalances.AsNoTracking().AsQueryable();
        if (storeId.HasValue) query = query.Where(b => b.StoreId == storeId.Value);
        if (productId.HasValue) query = query.Where(b => b.ProductId == productId.Value);
        return query.OrderBy(b => b.StoreId).ThenBy(b => b.ProductId)
            .Select(b => new InventoryBalance
            {
                StoreId = b.StoreId,
                ProductId = b.ProductId,
                Quantity = b.Quantity,
                LowStockThreshold = DefaultLowStockThreshold
            }).ToList();
    }

    public InventoryBalance? GetBalance(int storeId, int productId)
    {
        EnsureBalances(productId);
        var balance = db.InventoryBalances.AsNoTracking()
            .FirstOrDefault(b => b.StoreId == storeId && b.ProductId == productId);
        return balance is null ? null : new InventoryBalance
        {
            StoreId = balance.StoreId,
            ProductId = balance.ProductId,
            Quantity = balance.Quantity,
            LowStockThreshold = DefaultLowStockThreshold
        };
    }

    public IReadOnlyCollection<InventoryMovement> GetMovements(int? storeId, int? productId)
    {
        var query = db.InventoryMovements.AsNoTracking().AsQueryable();
        if (storeId.HasValue) query = query.Where(m => m.StoreId == storeId.Value);
        if (productId.HasValue) query = query.Where(m => m.ProductId == productId.Value);
        return query.ToList().OrderByDescending(m => m.CreatedAt).Select(ToDomain).ToList();
    }

    public void CommitChanges(IEnumerable<InventoryBalance> balances, IEnumerable<InventoryMovement> movements)
    {
        using var transaction = db.Database.BeginTransaction();
        foreach (var balance in balances)
        {
            var record = db.InventoryBalances.FirstOrDefault(b => b.StoreId == balance.StoreId && b.ProductId == balance.ProductId)
                ?? throw new InvalidOperationException("Store or product balance not found");
            if (balance.Quantity < 0) throw new InvalidOperationException("Inventory cannot be negative");
            record.Quantity = balance.Quantity;
        }
        db.InventoryMovements.AddRange(movements.Select(ToRecord));
        db.SaveChanges();
        transaction.Commit();
    }

    private void EnsureBalances(int? onlyProductId)
    {
        var catalog = products.SearchAsync(null, null, null, null, null).GetAwaiter().GetResult()
            .Where(p => !onlyProductId.HasValue || p.Id == onlyProductId.Value).ToList();
        if (catalog.Count == 0) return;
        var productIds = catalog.Select(p => p.Id).ToList();
        var storeIds = stores.GetStores().Select(s => s.Id).ToList();
        if (storeIds.Count == 0) return;
        var existing = db.InventoryBalances.AsNoTracking()
            .Where(b => storeIds.Contains(b.StoreId) && productIds.Contains(b.ProductId))
            .Select(b => new { b.StoreId, b.ProductId }).ToList()
            .Select(x => (x.StoreId, x.ProductId)).ToHashSet();
        var missing = catalog.SelectMany(product => storeIds.Select(storeId => (product, storeId)))
            .Where(item => !existing.Contains((item.storeId, item.product.Id)))
            .Select(item => new PersistentInventoryBalance
            {
                StoreId = item.storeId,
                ProductId = item.product.Id,
                Quantity = item.storeId == 1 ? item.product.Stock : 0
            }).ToList();
        if (missing.Count == 0) return;
        db.InventoryBalances.AddRange(missing);
        db.SaveChanges();
    }

    private static PersistentInventoryMovement ToRecord(InventoryMovement movement) => new()
    {
        Id = movement.Id,
        StoreId = movement.StoreId,
        ProductId = movement.ProductId,
        Type = movement.Type.ToString(),
        QuantityChange = movement.QuantityChange,
        QuantityAfter = movement.QuantityAfter,
        RelatedStoreId = movement.RelatedStoreId,
        Reference = movement.Reference,
        Note = movement.Note,
        CreatedAt = movement.CreatedAt
    };

    private static InventoryMovement ToDomain(PersistentInventoryMovement movement)
    {
        Enum.TryParse<InventoryMovementType>(movement.Type, out var type);
        return new InventoryMovement
        {
            Id = movement.Id,
            StoreId = movement.StoreId,
            ProductId = movement.ProductId,
            Type = type,
            QuantityChange = movement.QuantityChange,
            QuantityAfter = movement.QuantityAfter,
            RelatedStoreId = movement.RelatedStoreId,
            Reference = movement.Reference,
            Note = movement.Note,
            CreatedAt = movement.CreatedAt
        };
    }
}
