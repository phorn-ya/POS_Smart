using System.Collections.Concurrent;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryReceiptReprintRepository : IReceiptReprintRepository
{
    private readonly ConcurrentDictionary<string, ReceiptReprint> _reprints = new();

    public ReceiptReprint Add(ReceiptReprint reprint)
    {
        _reprints[reprint.Id] = reprint;
        return reprint;
    }

    public IReadOnlyCollection<ReceiptReprint> GetAll() => _reprints.Values.ToList();
}
