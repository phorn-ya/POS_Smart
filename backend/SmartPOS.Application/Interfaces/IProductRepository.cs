using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IProductRepository
{
    Task<IReadOnlyCollection<Product>> SearchAsync(string? search, int? categoryId, bool? active,
        decimal? minPrice, decimal? maxPrice, CancellationToken cancellationToken = default);
    Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product?> UpdateAsync(Product product, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
