using System.Collections.Concurrent;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryPaymentRepository : IPaymentRepository
{
    private readonly ConcurrentDictionary<string, Payment> _payments = new();

    public Payment Add(Payment payment)
    {
        _payments[payment.Id] = payment;
        return payment;
    }

    public Payment? Get(string id) => _payments.TryGetValue(id, out var payment) ? payment : null;

    public Payment? Update(Payment payment)
    {
        if (!_payments.ContainsKey(payment.Id)) return null;
        _payments[payment.Id] = payment;
        return payment;
    }

    public IReadOnlyCollection<Payment> GetAll() => _payments.Values.ToList();
}
