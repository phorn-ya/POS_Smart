using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IInventoryRepository
{
    IReadOnlyCollection<Store> GetStores();
    IReadOnlyCollection<InventoryBalance> GetBalances(int? storeId, int? productId);
    InventoryBalance? GetBalance(int storeId, int productId);
    IReadOnlyCollection<InventoryMovement> GetMovements(int? storeId, int? productId);
    void CommitChanges(IEnumerable<InventoryBalance> balances, IEnumerable<InventoryMovement> movements);
}
