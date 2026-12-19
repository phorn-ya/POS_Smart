using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class CategoryService(ICategoryRepository repository)
{
    public async Task<IReadOnlyCollection<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => (await repository.GetAllAsync(cancellationToken)).Select(c => new CategoryDto(c.Id, c.Name, c.Active)).ToList();

    public async Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await repository.GetByIdAsync(id, cancellationToken);
        return category is null ? null : new CategoryDto(category.Id, category.Name, category.Active);
    }

    public async Task<CategoryDto?> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return null;
        var category = await repository.AddAsync(new Category { Name = request.Name.Trim(), Active = request.Active }, cancellationToken);
        return new CategoryDto(category.Id, category.Name, category.Active);
    }

    public async Task<CategoryDto?> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return null;
        var category = await repository.UpdateAsync(new Category { Id = id, Name = request.Name.Trim(), Active = request.Active }, cancellationToken);
        return category is null ? null : new CategoryDto(category.Id, category.Name, category.Active);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => repository.DeleteAsync(id, cancellationToken);
}
