using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class BarcodeScannerService(IProductRepository products, ICartRepository carts,
    IInventoryRepository inventory)
{
    public ShoppingCartDto CreateCart() => ToDto(carts.Create());

    public ShoppingCartDto? GetCart(string cartId)
    {
        var cart = carts.Get(cartId);
        return cart is null ? null : ToDto(cart);
    }

    public async Task<ScanResult> ScanAsync(string cartId, string barcode, CancellationToken cancellationToken = default)
    {
        var cart = carts.Get(cartId);
        if (cart is null) return ScanResult.NotFoundCart();

        var product = await products.GetByBarcodeAsync(barcode.Trim(), cancellationToken);
        if (product is null) return ScanResult.UnknownBarcode();
        if (!product.Active) return ScanResult.InactiveProduct();
        var availableStock = inventory.GetBalance(1, product.Id)?.Quantity ?? product.Stock;

        var items = cart.Items.ToList();
        var existing = items.FirstOrDefault(i => i.ProductId == product.Id);
        var requestedQuantity = existing is null ? 1 : existing.Quantity + 1;
        if (requestedQuantity > availableStock)
            return ScanResult.StockLimit(availableStock);

        if (existing is null)
        {
            items.Add(new CartItem
            {
                ProductId = product.Id,
                Name = product.Name,
                Barcode = product.Barcode,
                Price = product.Price,
                Quantity = 1
            });
        }
        else
        {
            var index = items.IndexOf(existing);
            items[index] = existing with { Quantity = requestedQuantity };
        }

        var updated = carts.Save(new ShoppingCart { Id = cart.Id, Items = items });
        return updated is null ? ScanResult.NotFoundCart() : ScanResult.Success(ToDto(updated));
    }

    public ShoppingCartDto? RemoveItem(string cartId, int productId)
    {
        var cart = carts.Get(cartId);
        if (cart is null) return null;
        var updated = carts.Save(new ShoppingCart
        {
            Id = cart.Id,
            Items = cart.Items.Where(i => i.ProductId != productId).ToList()
        });
        return updated is null ? null : ToDto(updated);
    }

    public async Task<CartQuantityResult> SetQuantityAsync(string cartId, int productId, int quantity,
        CancellationToken cancellationToken = default)
    {
        var cart = carts.Get(cartId);
        if (cart is null) return CartQuantityResult.NotFoundCart();
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return CartQuantityResult.ItemNotFound();

        if (quantity < 0) return CartQuantityResult.Invalid();
        if (quantity == 0)
            return CartQuantityResult.Success(RemoveItem(cartId, productId));

        var product = await products.GetByIdAsync(productId, cancellationToken);
        if (product is null) return CartQuantityResult.ItemNotFound();
        var availableStock = inventory.GetBalance(1, product.Id)?.Quantity ?? product.Stock;
        if (quantity > availableStock) return CartQuantityResult.StockLimit(availableStock);

        var items = cart.Items.Select(i => i.ProductId == productId ? i with { Quantity = quantity } : i).ToList();
        var updated = carts.Save(new ShoppingCart { Id = cart.Id, Items = items });
        return updated is null ? CartQuantityResult.NotFoundCart() : CartQuantityResult.Success(ToDto(updated));
    }

    public bool DeleteCart(string cartId) => carts.Delete(cartId);

    private static ShoppingCartDto ToDto(ShoppingCart cart)
    {
        var items = cart.Items.Select(i => new CartItemDto(i.ProductId, i.Name, i.Barcode, i.Price, i.Quantity)).ToList();
        return new ShoppingCartDto(cart.Id, items, items.Sum(i => i.Price * i.Quantity));
    }
}

public sealed record CartQuantityResult(string Status, ShoppingCartDto? Cart = null, string? Message = null)
{
    public static CartQuantityResult Success(ShoppingCartDto? cart) => new("success", cart);
    public static CartQuantityResult Invalid() => new("invalid", Message: "Quantity cannot be negative");
    public static CartQuantityResult ItemNotFound() => new("item_not_found", Message: "Cart item not found");
    public static CartQuantityResult NotFoundCart() => new("cart_not_found", Message: "Cart not found");
    public static CartQuantityResult StockLimit(int stock) => new("stock_limit", Message: $"Available stock is {stock}");
}

public sealed record ScanResult(string Status, ShoppingCartDto? Cart = null, string? Message = null)
{
    public static ScanResult Success(ShoppingCartDto cart) => new("success", cart);
    public static ScanResult UnknownBarcode() => new("unknown_barcode", Message: "Unknown barcode");
    public static ScanResult InactiveProduct() => new("inactive_product", Message: "Product is inactive");
    public static ScanResult StockLimit(int stock) => new("stock_limit", Message: $"Available stock is {stock}");
    public static ScanResult NotFoundCart() => new("cart_not_found", Message: "Cart not found");
}
