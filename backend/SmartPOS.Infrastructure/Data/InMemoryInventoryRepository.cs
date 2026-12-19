using SmartPOS.Application.Interfaces;
using SmartPOS.Application.Services;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryInventoryRepository : IInventoryRepository
{
    private readonly object _gate = new();
    private readonly List<Store> _stores =
    [
        new Store { Id = 1, Name = "Main Store" },
        new Store { Id = 2, Name = "Branch Store" }
    ];
    private readonly List<InventoryBalance> _balances;
    private readonly List<InventoryMovement> _movements = [];

    public InMemoryInventoryRepository(IProductRepository products)
    {
        var catalog = products.SearchAsync(null, null, null, null, null).GetAwaiter().GetResult();
        _balances = catalog.SelectMany(p => _stores.Select(store => new InventoryBalance
        {
            StoreId = store.Id,
            ProductId = p.Id,
            Quantity = store.Id == 1 ? p.Stock : 0,
            LowStockThreshold = 10
        })).ToList();
    }

    public IReadOnlyCollection<Store> GetStores()
    {
        lock (_gate) return _stores.ToList();
    }

    public IReadOnlyCollection<InventoryBalance> GetBalances(int? storeId, int? productId)
    {
        lock (_gate)
        {
            IEnumerable<InventoryBalance> query = _balances;
            if (storeId.HasValue) query = query.Where(b => b.StoreId == storeId);
            if (productId.HasValue) query = query.Where(b => b.ProductId == productId);
            return query.ToList();
        }
    }

    public InventoryBalance? GetBalance(int storeId, int productId)
    {
        lock (_gate) return _balances.FirstOrDefault(b => b.StoreId == storeId && b.ProductId == productId);
    }

    public IReadOnlyCollection<InventoryMovement> GetMovements(int? storeId, int? productId)
    {
        lock (_gate)
        {
            IEnumerable<InventoryMovement> query = _movements;
            if (storeId.HasValue) query = query.Where(m => m.StoreId == storeId);
            if (productId.HasValue) query = query.Where(m => m.ProductId == productId);
            return query.ToList();
        }
    }

    public void SaveBalances(IEnumerable<InventoryBalance> balances)
    {
        lock (_gate)
        {
            foreach (var balance in balances)
            {
                var index = _balances.FindIndex(b => b.StoreId == balance.StoreId && b.ProductId == balance.ProductId);
                if (index >= 0) _balances[index] = balance;
            }
        }
    }

    public InventoryMovement AddMovement(InventoryMovement movement)
    {
        lock (_gate)
        {
            _movements.Add(movement);
            return movement;
        }
    }
}
