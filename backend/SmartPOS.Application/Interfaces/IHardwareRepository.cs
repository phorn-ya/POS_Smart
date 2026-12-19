using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IHardwareRepository
{
    HardwareDevice Add(HardwareDevice device);
    HardwareDevice? Get(string id);
    HardwareDevice? Update(HardwareDevice device);
    IReadOnlyCollection<HardwareDevice> GetAll(int? storeId = null);
    HardwareMaintenance AddMaintenance(HardwareMaintenance maintenance);
    IReadOnlyCollection<HardwareMaintenance> GetMaintenance(string? deviceId = null);
    HardwareTroubleshootingLog AddTroubleshooting(HardwareTroubleshootingLog log);
    IReadOnlyCollection<HardwareTroubleshootingLog> GetTroubleshooting(string? deviceId = null);
}
