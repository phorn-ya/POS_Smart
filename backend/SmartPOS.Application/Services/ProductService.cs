using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class ProductService(IProductRepository repository)
{
    public async Task<IReadOnlyCollection<ProductDto>> SearchAsync(string? search, int? categoryId, bool? active,
        decimal? minPrice, decimal? maxPrice, CancellationToken cancellationToken = default)
    {
        var products = await repository.SearchAsync(search, categoryId, active, minPrice, maxPrice, cancellationToken);
        return products.Select(ToDto).ToList();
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
        return product is null ? null : ToDto(product);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => repository.DeleteAsync(id, cancellationToken);

    private static bool IsValid(string name, string barcode, decimal price, int stock)
        => !string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(barcode) && price >= 0 && stock >= 0;

    private static ProductDto ToDto(Product product)
        => new(product.Id, product.Name, product.Barcode, product.Price, product.Stock,
            product.CategoryId, product.ImageUrl, product.Active);
}
