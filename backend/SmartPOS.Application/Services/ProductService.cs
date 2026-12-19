using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.Services;

public sealed class ProductService(IProductRepository repository, IInventoryRepository inventory)
{
    public async Task<IReadOnlyCollection<ProductDto>> SearchAsync(string? search, int? categoryId, bool? active,
        decimal? minPrice, decimal? maxPrice, CancellationToken cancellationToken = default)
    {
        var products = await repository.SearchAsync(search, categoryId, active, minPrice, maxPrice, cancellationToken);
        var stockByProduct = inventory.GetBalances(1, null).ToDictionary(balance => balance.ProductId,
            balance => balance.Quantity);
        return products.Select(product => ToDto(product,
            stockByProduct.GetValueOrDefault(product.Id, product.Stock))).ToList();
    }

    public async Task<ProductDto?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        var product = await repository.GetByBarcodeAsync(barcode, cancellationToken);
        return product is null ? null : ToDto(product);
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await repository.GetByIdAsync(id, cancellationToken);
        return product is null ? null : ToDto(product);
    }

    public async Task<ProductDto?> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsValid(request.Name, request.Barcode, request.Price, request.Stock))
            return null;
        if (await repository.GetByBarcodeAsync(request.Barcode, cancellationToken) is not null)
            return null;

        var product = await repository.AddAsync(new Product
        {
            Name = request.Name.Trim(),
            Barcode = request.Barcode.Trim(),
            Price = request.Price,
            Stock = request.Stock,
            CategoryId = request.CategoryId,
            Active = request.Active
        }, cancellationToken);
        inventory.GetBalance(1, product.Id);
        return ToDto(product);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsValid(request.Name, request.Barcode, request.Price, request.Stock))
            return null;
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
            return null;
        var barcodeOwner = await repository.GetByBarcodeAsync(request.Barcode, cancellationToken);
        if (barcodeOwner is not null && barcodeOwner.Id != id)
            return null;

        var product = await repository.UpdateAsync(new Product
        {
            Id = id,
            Name = request.Name.Trim(),
            Barcode = request.Barcode.Trim(),
            Price = request.Price,
            Stock = request.Stock,
            CategoryId = request.CategoryId,
            ImageUrl = request.ImageUrl,
            Active = request.Active
        }, cancellationToken);
        if (product is not null)
        {
            var balance = inventory.GetBalance(1, product.Id);
            if (balance is not null && balance.Quantity != request.Stock)
            {
                var now = DateTimeOffset.UtcNow;
                inventory.CommitChanges([balance with { Quantity = request.Stock }], [new InventoryMovement
                {
                    StoreId = 1,
                    ProductId = product.Id,
                    Type = InventoryMovementType.Adjustment,
                    QuantityChange = request.Stock - balance.Quantity,
                    QuantityAfter = request.Stock,
                    Reference = "product-update",
                    Note = "Stock updated from product management",
                    CreatedAt = now
                }]);
            }
        }
        return product is null ? null : ToDto(product);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => repository.DeleteAsync(id, cancellationToken);

    private static bool IsValid(string name, string barcode, decimal price, int stock)
        => !string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(barcode) && price >= 0 && stock >= 0;

    private ProductDto ToDto(Product product, int? stock = null)
        => new(product.Id, product.Name, product.Barcode, product.Price,
            stock ?? inventory.GetBalance(1, product.Id)?.Quantity ?? product.Stock,
            product.CategoryId, product.ImageUrl, product.Active);
}
