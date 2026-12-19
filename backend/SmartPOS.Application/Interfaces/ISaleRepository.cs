using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface ISaleRepository
{
    Sale Add(Sale sale);
    Sale? Get(string id);
    IReadOnlyCollection<Sale> GetAll();
    Sale? Update(Sale sale);
}
