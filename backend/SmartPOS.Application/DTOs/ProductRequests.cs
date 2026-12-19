namespace SmartPOS.Application.DTOs;

public sealed record CreateProductRequest(string Name, string Barcode, decimal Price, int Stock,
    int? CategoryId, bool Active = true);

public sealed record UpdateProductRequest(string Name, string Barcode, decimal Price, int Stock,
    int? CategoryId, string? ImageUrl, bool Active);

public sealed record CreateCategoryRequest(string Name, bool Active = true);

public sealed record UpdateCategoryRequest(string Name, bool Active);
