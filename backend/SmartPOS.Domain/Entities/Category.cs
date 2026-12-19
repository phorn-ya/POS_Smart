namespace SmartPOS.Domain.Entities;

public sealed record Category
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public bool Active { get; init; } = true;
}
