using SmartPOS.Domain.Enums;

namespace SmartPOS.Domain.Entities;

public sealed record User
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Username { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public bool Active { get; init; } = true;
}

public sealed record AuthSession
{
    public string Token { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; init; }
}
