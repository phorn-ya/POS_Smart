using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryCartRepository : ICartRepository
{
    private readonly Dictionary<string, ShoppingCart> _carts = [];
    private readonly object _gate = new();

    public ShoppingCart Create()
    {
        lock (_gate)
        {
            var cart = new ShoppingCart();
            _carts[cart.Id] = cart;
            return cart;
        }
    }

    public ShoppingCart? Get(string id)
    {
        lock (_gate)
            return _carts.TryGetValue(id, out var cart) ? Clone(cart) : null;
    }

    public ShoppingCart? Save(ShoppingCart cart)
    {
        lock (_gate)
        {
            if (!_carts.ContainsKey(cart.Id)) return null;
            var saved = Clone(cart);
            _carts[cart.Id] = saved;
            return Clone(saved);
        }
    }

    public bool Delete(string id)
    {
        lock (_gate) return _carts.Remove(id);
    }

    private static ShoppingCart Clone(ShoppingCart cart) => new()
    {
        Id = cart.Id,
        Items = cart.Items.Select(i => i with { }).ToList()
    };
}
