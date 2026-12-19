using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IPaymentRepository
{
    Payment Add(Payment payment);
    Payment? Get(string id);
    Payment? Update(Payment payment);
    IReadOnlyCollection<Payment> GetAll();
}
