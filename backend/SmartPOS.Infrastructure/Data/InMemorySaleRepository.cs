using System.Collections.Concurrent;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemorySaleRepository : ISaleRepository
{
    private readonly ConcurrentDictionary<string, Sale> _sales = new();

    public Sale Add(Sale sale)
    {
        _sales[sale.Id] = sale;
        return sale;
    }

    public Sale? Get(string id) => _sales.TryGetValue(id, out var sale) ? sale : null;

    public IReadOnlyCollection<Sale> GetAll() => _sales.Values.ToList();

    public Sale? Update(Sale sale)
    {
        if (!_sales.ContainsKey(sale.Id)) return null;
        _sales[sale.Id] = sale;
        return sale;
    }
}
