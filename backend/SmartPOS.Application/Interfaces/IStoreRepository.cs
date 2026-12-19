using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IStoreRepository
{
    IReadOnlyCollection<Store> GetStores();
    Store? GetStore(int id);
    Store Add(Store store);
    Store? Update(Store store);
    IReadOnlyCollection<PosTerminal> GetTerminals(int? storeId = null);
    PosTerminal AddTerminal(PosTerminal terminal);
    IReadOnlyCollection<string> GetEmployees(int storeId);
    void AssignEmployee(int storeId, string userId);
    void RemoveEmployee(int storeId, string userId);
}
