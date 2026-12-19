using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryHardwareRepository : IHardwareRepository
{
    private readonly object _gate = new();
    private readonly JsonStateFile<HardwareState>? _stateFile;
    private readonly List<HardwareDevice> _devices;
    private readonly List<HardwareMaintenance> _maintenance;
    private readonly List<HardwareTroubleshootingLog> _troubleshooting;

    public InMemoryHardwareRepository(string? stateFile = null)
    {
        _stateFile = string.IsNullOrWhiteSpace(stateFile) ? null : new JsonStateFile<HardwareState>(stateFile, () => new());
        var state = _stateFile?.Load() ?? new HardwareState();
        _devices = state.Devices;
        _maintenance = state.Maintenance;
        _troubleshooting = state.Troubleshooting;
    }

    public HardwareDevice Add(HardwareDevice device)
    {
        lock (_gate)
        {
            _devices.Add(device);
            Persist();
            return device;
        }
    }

    public HardwareDevice? Get(string id)
    {
        lock (_gate) return _devices.FirstOrDefault(d => d.Id == id);
    }

    public HardwareDevice? Update(HardwareDevice device)
    {
        lock (_gate)
        {
            var index = _devices.FindIndex(d => d.Id == device.Id);
            if (index < 0) return null;
            _devices[index] = device;
            Persist();
            return device;
        }
    }

    public IReadOnlyCollection<HardwareDevice> GetAll(int? storeId = null)
    {
        lock (_gate)
        {
            IEnumerable<HardwareDevice> query = _devices;
            if (storeId.HasValue) query = query.Where(d => d.StoreId == storeId);
            return query.ToList();
        }
    }

    public HardwareMaintenance AddMaintenance(HardwareMaintenance maintenance)
    {
        lock (_gate)
        {
            _maintenance.Add(maintenance);
            Persist();
            return maintenance;
        }
    }

    public IReadOnlyCollection<HardwareMaintenance> GetMaintenance(string? deviceId = null)
    {
        lock (_gate)
        {
            IEnumerable<HardwareMaintenance> query = _maintenance;
            if (!string.IsNullOrWhiteSpace(deviceId)) query = query.Where(m => m.DeviceId == deviceId);
            return query.OrderByDescending(m => m.PerformedAt).ToList();
        }
    }

    public HardwareTroubleshootingLog AddTroubleshooting(HardwareTroubleshootingLog log)
    {
        lock (_gate)
        {
            _troubleshooting.Add(log);
            Persist();
            return log;
        }
    }

    public IReadOnlyCollection<HardwareTroubleshootingLog> GetTroubleshooting(string? deviceId = null)
    {
        lock (_gate)
        {
            IEnumerable<HardwareTroubleshootingLog> query = _troubleshooting;
            if (!string.IsNullOrWhiteSpace(deviceId)) query = query.Where(l => l.DeviceId == deviceId);
            return query.OrderByDescending(l => l.LoggedAt).ToList();
        }
    }

    private void Persist() => _stateFile?.Save(new HardwareState
    {
        Devices = _devices.ToList(),
        Maintenance = _maintenance.ToList(),
        Troubleshooting = _troubleshooting.ToList()
    });

    private sealed class HardwareState
    {
        public List<HardwareDevice> Devices { get; set; } = [];
        public List<HardwareMaintenance> Maintenance { get; set; } = [];
        public List<HardwareTroubleshootingLog> Troubleshooting { get; set; } = [];
    }
}
