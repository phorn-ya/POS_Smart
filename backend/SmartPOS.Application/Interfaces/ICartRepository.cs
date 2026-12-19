using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface ICartRepository
{
    ShoppingCart Create();
    ShoppingCart? Get(string id);
    ShoppingCart? Save(ShoppingCart cart);
    bool Delete(string id);
}
