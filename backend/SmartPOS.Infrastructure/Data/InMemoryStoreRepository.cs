using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryStoreRepository : IStoreRepository
{
    private readonly object _gate = new();
    private readonly List<Store> _stores =
    [
        new Store { Id = 1, Name = "Main Store", Address = "Cambodia", Phone = "", Active = true },
        new Store { Id = 2, Name = "Branch Store", Address = "", Phone = "", Active = true }
    ];
    private readonly List<PosTerminal> _terminals = [];
    private readonly Dictionary<int, HashSet<string>> _employees = [];

    public IReadOnlyCollection<Store> GetStores()
    {
        lock (_gate) return _stores.ToList();
    }

    public Store? GetStore(int id)
    {
        lock (_gate) return _stores.FirstOrDefault(s => s.Id == id);
    }

    public Store Add(Store store)
    {
        lock (_gate)
        {
            var created = store with { Id = _stores.Count == 0 ? 1 : _stores.Max(s => s.Id) + 1 };
            _stores.Add(created);
            return created;
        }
    }

    public Store? Update(Store store)
    {
        lock (_gate)
        {
            var index = _stores.FindIndex(s => s.Id == store.Id);
            if (index < 0) return null;
            _stores[index] = store;
            return store;
        }
    }

    public IReadOnlyCollection<PosTerminal> GetTerminals(int? storeId = null)
    {
        lock (_gate)
        {
            IEnumerable<PosTerminal> query = _terminals;
            if (storeId.HasValue) query = query.Where(t => t.StoreId == storeId);
            return query.ToList();
        }
    }

    public PosTerminal AddTerminal(PosTerminal terminal)
    {
        lock (_gate)
        {
            var created = terminal with { Id = Guid.NewGuid().ToString("N") };
            _terminals.Add(created);
            return created;
        }
    }

    public IReadOnlyCollection<string> GetEmployees(int storeId)
    {
        lock (_gate) return _employees.TryGetValue(storeId, out var ids) ? ids.ToList() : [];
    }

    public void AssignEmployee(int storeId, string userId)
    {
        lock (_gate)
        {
            if (!_employees.TryGetValue(storeId, out var ids))
            {
                ids = [];
                _employees[storeId] = ids;
            }
            ids.Add(userId);
        }
    }

    public void RemoveEmployee(int storeId, string userId)
    {
        lock (_gate)
        {
            if (_employees.TryGetValue(storeId, out var ids))
                ids.Remove(userId);
        }
    }
}
