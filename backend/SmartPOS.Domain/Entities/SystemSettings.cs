namespace SmartPOS.Domain.Entities;

public sealed record SystemSettings
{
    public string StoreName { get; init; } = "SmartPOS";
    public string StoreAddress { get; init; } = string.Empty;
    public string StorePhone { get; init; } = string.Empty;
    public string CurrencyCode { get; init; } = "USD";
    public string CurrencySymbol { get; init; } = "$";
    public decimal TaxPercent { get; init; }
    public bool TaxInclusive { get; init; }
    public string ReceiptTemplate { get; init; } = "default";
    public string ReceiptHeader { get; init; } = string.Empty;
    public string ReceiptFooter { get; init; } = "Thank you";
}

public sealed record RolePermission
{
    public string Role { get; init; } = string.Empty;
    public string Permission { get; init; } = string.Empty;
    public bool Allowed { get; init; }
}

public sealed record AuditEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public string? ActorUserId { get; init; }
    public string? ActorName { get; init; }
    public string Action { get; init; } = string.Empty;
    public string? EntityType { get; init; }
    public string? EntityId { get; init; }
    public string? Detail { get; init; }
}

public sealed record BackupConfiguration
{
    public bool Enabled { get; init; }
    public string Schedule { get; init; } = "daily";
    public string Destination { get; init; } = "backups";
    public int RetentionDays { get; init; } = 30;
    public DateTimeOffset? LastRunAt { get; init; }
}
