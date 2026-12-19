namespace SmartPOS.Application.DTOs;

public sealed record ProductDto(int Id, string Name, string Barcode, decimal Price, int Stock,
    int? CategoryId, string? ImageUrl, bool Active);
