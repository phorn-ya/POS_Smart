using SmartPOS.Domain.Enums;

namespace SmartPOS.Domain.Entities;

public sealed record HardwareDevice
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public int? StoreId { get; init; }
    public string Name { get; init; } = string.Empty;
    public HardwareType Type { get; init; }
    public string SerialNumber { get; init; } = string.Empty;
    public string? Manufacturer { get; init; }
    public string? Model { get; init; }
    public DateTimeOffset? PurchaseDate { get; init; }
    public DateTimeOffset? WarrantyExpiresAt { get; init; }
    public HardwareStatus Status { get; init; } = HardwareStatus.Active;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed record HardwareMaintenance
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string DeviceId { get; init; } = string.Empty;
    public DateTimeOffset PerformedAt { get; init; }
    public string Description { get; init; } = string.Empty;
    public string? PerformedBy { get; init; }
    public decimal? Cost { get; init; }
    public string? NextAction { get; init; }
}

public sealed record HardwareTroubleshootingLog
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string DeviceId { get; init; } = string.Empty;
    public DateTimeOffset LoggedAt { get; init; }
    public string Issue { get; init; } = string.Empty;
    public string? Resolution { get; init; }
    public string? LoggedBy { get; init; }
    public bool Resolved { get; init; }
}
