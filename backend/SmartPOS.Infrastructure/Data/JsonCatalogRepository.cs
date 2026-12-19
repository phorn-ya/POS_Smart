using System.Text.Json;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class JsonCatalogRepository : IProductRepository, ICategoryRepository
{
    private readonly string _file;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private CatalogData _data;

    public JsonCatalogRepository(string file)
    {
        _file = file;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        _data = File.Exists(file)
            ? JsonSerializer.Deserialize<CatalogData>(File.ReadAllText(file)) ?? Seed()
            : Seed();
        if (!File.Exists(file)) Persist();
    }

    public async Task<IReadOnlyCollection<Product>> SearchAsync(string? search, int? categoryId, bool? active,
        decimal? minPrice, decimal? maxPrice, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            IEnumerable<Product> query = _data.Products;
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(p => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                         p.Barcode.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
            if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId);
            if (active.HasValue) query = query.Where(p => p.Active == active);
            if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
            if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);
            return query.OrderBy(p => p.Name).ToList();
        }
        finally { _gate.Release(); }
    }

    public async Task<Product?> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return _data.Products.FirstOrDefault(p => p.Barcode.Equals(barcode, StringComparison.OrdinalIgnoreCase)); }
        finally { _gate.Release(); }
    }

    public async Task<Product?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return _data.Products.FirstOrDefault(p => p.Id == id); }
        finally { _gate.Release(); }
    }

    async Task<Product?> IProductRepository.GetByIdAsync(int id, CancellationToken cancellationToken)
        => await GetProductByIdAsync(id, cancellationToken);

    public async Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var created = product with { Id = _data.Products.Count == 0 ? 1 : _data.Products.Max(p => p.Id) + 1 };
            _data.Products.Add(created);
            Persist();
            return created;
        }
        finally { _gate.Release(); }
    }

    public async Task<Product?> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var index = _data.Products.FindIndex(p => p.Id == product.Id);
            if (index < 0) return null;
            _data.Products[index] = product;
            Persist();
            return product;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var removed = _data.Products.RemoveAll(p => p.Id == id) > 0;
            if (removed) Persist();
            return removed;
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyCollection<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return _data.Categories.OrderBy(c => c.Name).ToList(); }
        finally { _gate.Release(); }
    }

    public async Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return _data.Categories.FirstOrDefault(c => c.Id == id); }
        finally { _gate.Release(); }
    }

    public async Task<Category> AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var created = category with { Id = _data.Categories.Count == 0 ? 1 : _data.Categories.Max(c => c.Id) + 1 };
            _data.Categories.Add(created);
            Persist();
            return created;
        }
        finally { _gate.Release(); }
    }

    public async Task<Category?> UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var index = _data.Categories.FindIndex(c => c.Id == category.Id);
            if (index < 0) return null;
            _data.Categories[index] = category;
            Persist();
            return category;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> DeleteAsyncCategory(int id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var removed = _data.Categories.RemoveAll(c => c.Id == id) > 0;
            if (removed) Persist();
            return removed;
        }
        finally { _gate.Release(); }
    }

    async Task<bool> ICategoryRepository.DeleteAsync(int id, CancellationToken cancellationToken)
        => await DeleteAsyncCategory(id, cancellationToken);

    private void Persist()
        => File.WriteAllText(_file, JsonSerializer.Serialize(_data, _jsonOptions));

    private static CatalogData Seed() => new()
    {
        Categories =
        [
            new Category { Id = 1, Name = "Beverages", Active = true },
            new Category { Id = 2, Name = "Dairy", Active = true }
        ],
        Products =
        [
            new Product { Id = 1, Name = "Coca-Cola", Barcode = "10001", Price = 0.75m, Stock = 100, CategoryId = 1, Active = true },
            new Product { Id = 2, Name = "Water", Barcode = "10002", Price = 0.50m, Stock = 200, CategoryId = 1, Active = true },
            new Product { Id = 3, Name = "Milk", Barcode = "10003", Price = 2.00m, Stock = 50, CategoryId = 2, Active = true }
        ]
    };

    public sealed class CatalogData
    {
        public List<Product> Products { get; set; } = [];
        public List<Category> Categories { get; set; } = [];
    }
}
