using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemorySystemRepository : ISystemRepository
{
    private readonly object _gate = new();
    private SystemSettings _settings = new();
    private BackupConfiguration _backup = new();
    private readonly List<RolePermission> _permissions =
    [
        new() { Role = "Admin", Permission = "*", Allowed = true },
        new() { Role = "Manager", Permission = "Reports", Allowed = true },
        new() { Role = "Cashier", Permission = "Sales", Allowed = true },
        new() { Role = "InventoryStaff", Permission = "Inventory", Allowed = true }
    ];
    private readonly List<AuditEntry> _audits = [];

    public SystemSettings GetSettings()
    {
        lock (_gate) return _settings;
    }

    public SystemSettings UpdateSettings(SystemSettings settings)
    {
        lock (_gate)
        {
            _settings = settings;
            return settings;
        }
    }

    public IReadOnlyCollection<RolePermission> GetPermissions()
    {
        lock (_gate) return _permissions.ToList();
    }

    public RolePermission UpdatePermission(RolePermission permission)
    {
        lock (_gate)
        {
            var index = _permissions.FindIndex(p =>
                p.Role.Equals(permission.Role, StringComparison.OrdinalIgnoreCase) &&
                p.Permission.Equals(permission.Permission, StringComparison.OrdinalIgnoreCase));
            if (index >= 0) _permissions[index] = permission;
            else _permissions.Add(permission);
            return permission;
        }
    }

    public AuditEntry AddAudit(AuditEntry entry)
    {
        lock (_gate)
        {
            _audits.Insert(0, entry);
            if (_audits.Count > 5000) _audits.RemoveAt(_audits.Count - 1);
            return entry;
        }
    }

    public IReadOnlyCollection<AuditEntry> GetAudits(int limit = 200)
    {
        lock (_gate) return _audits.Take(Math.Clamp(limit, 1, 5000)).ToList();
    }

    public BackupConfiguration GetBackupConfiguration()
    {
        lock (_gate) return _backup;
    }

    public BackupConfiguration UpdateBackupConfiguration(BackupConfiguration configuration)
    {
        lock (_gate)
        {
            _backup = configuration;
            return configuration;
        }
    }
}
