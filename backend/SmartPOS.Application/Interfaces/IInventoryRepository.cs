using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IInventoryRepository
{
    IReadOnlyCollection<Store> GetStores();
    IReadOnlyCollection<InventoryBalance> GetBalances(int? storeId, int? productId);
    InventoryBalance? GetBalance(int storeId, int productId);
    IReadOnlyCollection<InventoryMovement> GetMovements(int? storeId, int? productId);
    void SaveBalances(IEnumerable<InventoryBalance> balances);
    InventoryMovement AddMovement(InventoryMovement movement);
}
