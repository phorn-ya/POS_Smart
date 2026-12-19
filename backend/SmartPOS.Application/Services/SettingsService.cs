using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class SettingsService(ISystemRepository system)
{
    public SystemSettingsDto GetSettings() => ToSettingsDto(system.GetSettings());

    public SystemSettingsDto UpdateSettings(SystemSettingsDto request)
    {
        if (request.TaxPercent < 0 || request.TaxPercent > 100)
            throw new ArgumentOutOfRangeException(nameof(request), "Tax percent must be between 0 and 100");
        if (string.IsNullOrWhiteSpace(request.CurrencyCode) ||
            string.IsNullOrWhiteSpace(request.CurrencySymbol))
            throw new ArgumentException("Currency code and symbol are required");
        return ToSettingsDto(system.UpdateSettings(new SystemSettings
        {
            StoreName = request.StoreName.Trim(),
            StoreAddress = request.StoreAddress.Trim(),
            StorePhone = request.StorePhone.Trim(),
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            CurrencySymbol = request.CurrencySymbol.Trim(),
            TaxPercent = request.TaxPercent,
            TaxInclusive = request.TaxInclusive,
            ReceiptTemplate = request.ReceiptTemplate.Trim(),
            ReceiptHeader = request.ReceiptHeader,
            ReceiptFooter = request.ReceiptFooter
        }));
    }

    public IReadOnlyCollection<RolePermissionDto> GetPermissions()
        => system.GetPermissions().Select(p => new RolePermissionDto(p.Role, p.Permission, p.Allowed)).ToList();

    public RolePermissionDto UpdatePermission(RolePermissionDto request)
    {
        var permission = system.UpdatePermission(new RolePermission
        {
            Role = request.Role.Trim(),
            Permission = request.Permission.Trim(),
            Allowed = request.Allowed
        });
        return new RolePermissionDto(permission.Role, permission.Permission, permission.Allowed);
    }

    public AuditEntryDto AddAudit(string? actorUserId, string? actorName, string action,
        string? entityType = null, string? entityId = null, string? detail = null)
    {
        var entry = system.AddAudit(new AuditEntry
        {
            ActorUserId = actorUserId,
            ActorName = actorName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Detail = detail
        });
        return ToAuditDto(entry);
    }

    public IReadOnlyCollection<AuditEntryDto> GetAudits(int limit = 200)
        => system.GetAudits(limit).Select(ToAuditDto).ToList();

    public BackupConfigurationDto GetBackupConfiguration()
        => ToBackupDto(system.GetBackupConfiguration());

    public BackupConfigurationDto UpdateBackupConfiguration(BackupConfigurationDto request)
    {
        if (request.RetentionDays < 1) throw new ArgumentOutOfRangeException(nameof(request),
            "Retention days must be at least 1");
        var configuration = system.UpdateBackupConfiguration(new BackupConfiguration
        {
            Enabled = request.Enabled,
            Schedule = request.Schedule.Trim(),
            Destination = request.Destination.Trim(),
            RetentionDays = request.RetentionDays,
            LastRunAt = request.LastRunAt
        });
        return ToBackupDto(configuration);
    }

    private static SystemSettingsDto ToSettingsDto(SystemSettings settings) =>
        new(settings.StoreName, settings.StoreAddress, settings.StorePhone, settings.CurrencyCode,
            settings.CurrencySymbol, settings.TaxPercent, settings.TaxInclusive,
            settings.ReceiptTemplate, settings.ReceiptHeader, settings.ReceiptFooter);

    private static AuditEntryDto ToAuditDto(AuditEntry entry) =>
        new(entry.Id, entry.Timestamp, entry.ActorUserId, entry.ActorName, entry.Action,
            entry.EntityType, entry.EntityId, entry.Detail);

    private static BackupConfigurationDto ToBackupDto(BackupConfiguration configuration) =>
        new(configuration.Enabled, configuration.Schedule, configuration.Destination,
            configuration.RetentionDays, configuration.LastRunAt);
}
