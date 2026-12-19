using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class StoreService(IStoreRepository stores, IAuthRepository auth, IPosTransactionRepository transactions)
{
    public IReadOnlyCollection<StoreDto> GetStores()
        => stores.GetStores().Select(ToDto).ToList();

    public StoreDto? GetStore(int id)
    {
        var store = stores.GetStore(id);
        return store is null ? null : ToDto(store);
    }

    public StoreDto? Create(StoreRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return null;
        return ToDto(stores.Add(new Store
        {
            Name = request.Name.Trim(),
            Address = request.Address.Trim(),
            Phone = request.Phone.Trim(),
            Active = request.Active
        }));
    }

    public StoreDto? Update(int id, StoreRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return null;
        var store = stores.Update(new Store
        {
            Id = id,
            Name = request.Name.Trim(),
            Address = request.Address.Trim(),
            Phone = request.Phone.Trim(),
            Active = request.Active
        });
        return store is null ? null : ToDto(store);
    }

    public bool AssignEmployee(int storeId, string userId)
    {
        if (stores.GetStore(storeId) is null || auth.Get(userId) is null) return false;
        stores.AssignEmployee(storeId, userId);
        return true;
    }

    public void RemoveEmployee(int storeId, string userId) => stores.RemoveEmployee(storeId, userId);

    public IReadOnlyCollection<string> GetEmployees(int storeId) => stores.GetEmployees(storeId);

    public PosTerminalDto? AddTerminal(int storeId, PosTerminalRequest request)
    {
        if (stores.GetStore(storeId) is null || string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.Code)) return null;
        var terminal = stores.AddTerminal(new PosTerminal
        {
            StoreId = storeId,
            Name = request.Name.Trim(),
            Code = request.Code.Trim(),
            Active = request.Active
        });
        return new PosTerminalDto(terminal.Id, terminal.StoreId, terminal.Name, terminal.Code, terminal.Active);
    }

    public IReadOnlyCollection<PosTerminalDto> GetTerminals(int? storeId = null)
        => stores.GetTerminals(storeId).Select(t =>
            new PosTerminalDto(t.Id, t.StoreId, t.Name, t.Code, t.Active)).ToList();

    public async Task<StoreSalesReportDto?> SalesReportAsync(int storeId, DateTimeOffset? from,
        DateTimeOffset? to, CancellationToken cancellationToken = default)
    {
        var store = stores.GetStore(storeId);
        if (store is null) return null;
        var sales = (await transactions.GetSalesAsync(cancellationToken))
            .Where(s => s.StoreId == storeId && s.Status != Domain.Entities.SaleStatus.Voided)
            .Where(s => !from.HasValue || s.CompletedAt >= from.Value)
            .Where(s => !to.HasValue || s.CompletedAt <= to.Value).ToList();
        var gross = sales.Sum(s => s.Total);
        var refunds = sales.Sum(s => s.Refunds.Sum(r => r.Amount));
        return new StoreSalesReportDto(storeId, store.Name, sales.Count, gross, refunds, gross - refunds);
    }

    private static StoreDto ToDto(Store store)
        => new(store.Id, store.Name, store.Address, store.Phone, store.Active);
}
