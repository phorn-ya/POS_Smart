using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.DTOs;

public sealed record HardwareDeviceRequest(int? StoreId, string Name, HardwareType Type,
    string SerialNumber, string? Manufacturer, string? Model, DateTimeOffset? PurchaseDate,
    DateTimeOffset? WarrantyExpiresAt, HardwareStatus Status = HardwareStatus.Active);

public sealed record HardwareDeviceDto(string Id, int? StoreId, string Name, HardwareType Type,
    string SerialNumber, string? Manufacturer, string? Model, DateTimeOffset? PurchaseDate,
    DateTimeOffset? WarrantyExpiresAt, HardwareStatus Status, DateTimeOffset CreatedAt);

public sealed record HardwareMaintenanceRequest(DateTimeOffset PerformedAt, string Description,
    string? PerformedBy, decimal? Cost, string? NextAction);

public sealed record HardwareTroubleshootingRequest(DateTimeOffset LoggedAt, string Issue,
    string? Resolution, string? LoggedBy, bool Resolved);
