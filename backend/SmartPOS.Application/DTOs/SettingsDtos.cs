namespace SmartPOS.Application.DTOs;

public sealed record SystemSettingsDto(string StoreName, string StoreAddress, string StorePhone,
    string CurrencyCode, string CurrencySymbol, decimal TaxPercent, bool TaxInclusive,
    string ReceiptTemplate, string ReceiptHeader, string ReceiptFooter);

public sealed record RolePermissionDto(string Role, string Permission, bool Allowed);

public sealed record AuditEntryDto(string Id, DateTimeOffset Timestamp, string? ActorUserId,
    string? ActorName, string Action, string? EntityType, string? EntityId, string? Detail);

public sealed record BackupConfigurationDto(bool Enabled, string Schedule, string Destination,
    int RetentionDays, DateTimeOffset? LastRunAt);
