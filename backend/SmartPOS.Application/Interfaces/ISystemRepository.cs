using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface ISystemRepository
{
    SystemSettings GetSettings();
    SystemSettings UpdateSettings(SystemSettings settings);
    IReadOnlyCollection<RolePermission> GetPermissions();
    RolePermission UpdatePermission(RolePermission permission);
    AuditEntry AddAudit(AuditEntry entry);
    IReadOnlyCollection<AuditEntry> GetAudits(int limit = 200);
    BackupConfiguration GetBackupConfiguration();
    BackupConfiguration UpdateBackupConfiguration(BackupConfiguration configuration);
}
