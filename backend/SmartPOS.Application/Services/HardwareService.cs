using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class HardwareService(IHardwareRepository hardware)
{
    public HardwareDeviceDto? Create(HardwareDeviceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.SerialNumber))
            return null;
        var device = hardware.Add(new HardwareDevice
        {
            StoreId = request.StoreId,
            Name = request.Name.Trim(),
            Type = request.Type,
            SerialNumber = request.SerialNumber.Trim(),
            Manufacturer = request.Manufacturer?.Trim(),
            Model = request.Model?.Trim(),
            PurchaseDate = request.PurchaseDate,
            WarrantyExpiresAt = request.WarrantyExpiresAt,
            Status = request.Status
        });
        return ToDto(device);
    }

    public HardwareDeviceDto? Update(string id, HardwareDeviceRequest request)
    {
        var existing = hardware.Get(id);
        if (existing is null || string.IsNullOrWhiteSpace(request.Name) ||
            string.IsNullOrWhiteSpace(request.SerialNumber)) return null;
        var updated = hardware.Update(existing with
        {
            StoreId = request.StoreId,
            Name = request.Name.Trim(),
            Type = request.Type,
            SerialNumber = request.SerialNumber.Trim(),
            Manufacturer = request.Manufacturer?.Trim(),
            Model = request.Model?.Trim(),
            PurchaseDate = request.PurchaseDate,
            WarrantyExpiresAt = request.WarrantyExpiresAt,
            Status = request.Status
        });
        return updated is null ? null : ToDto(updated);
    }

    public HardwareDeviceDto? Get(string id)
    {
        var device = hardware.Get(id);
        return device is null ? null : ToDto(device);
    }

    public IReadOnlyCollection<HardwareDeviceDto> GetAll(int? storeId = null)
        => hardware.GetAll(storeId).Select(ToDto).ToList();

    public HardwareMaintenance? AddMaintenance(string deviceId, HardwareMaintenanceRequest request)
    {
        if (hardware.Get(deviceId) is null || string.IsNullOrWhiteSpace(request.Description)) return null;
        return hardware.AddMaintenance(new HardwareMaintenance
        {
            DeviceId = deviceId,
            PerformedAt = request.PerformedAt,
            Description = request.Description.Trim(),
            PerformedBy = request.PerformedBy?.Trim(),
            Cost = request.Cost,
            NextAction = request.NextAction?.Trim()
        });
    }

    public IReadOnlyCollection<HardwareMaintenance> GetMaintenance(string? deviceId = null)
        => hardware.GetMaintenance(deviceId);

    public HardwareTroubleshootingLog? AddTroubleshooting(string deviceId, HardwareTroubleshootingRequest request)
    {
        if (hardware.Get(deviceId) is null || string.IsNullOrWhiteSpace(request.Issue)) return null;
        return hardware.AddTroubleshooting(new HardwareTroubleshootingLog
        {
            DeviceId = deviceId,
            LoggedAt = request.LoggedAt,
            Issue = request.Issue.Trim(),
            Resolution = request.Resolution?.Trim(),
            LoggedBy = request.LoggedBy?.Trim(),
            Resolved = request.Resolved
        });
    }

    public IReadOnlyCollection<HardwareTroubleshootingLog> GetTroubleshooting(string? deviceId = null)
        => hardware.GetTroubleshooting(deviceId);

    private static HardwareDeviceDto ToDto(HardwareDevice device) =>
        new(device.Id, device.StoreId, device.Name, device.Type, device.SerialNumber,
            device.Manufacturer, device.Model, device.PurchaseDate, device.WarrantyExpiresAt,
            device.Status, device.CreatedAt);
}
