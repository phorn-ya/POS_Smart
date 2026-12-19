using System.Collections.Concurrent;
using System.Security.Cryptography;
using SmartPOS.Application.Interfaces;
using SmartPOS.Application.Services;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Infrastructure.Data;

public sealed class InMemoryAuthRepository : IAuthRepository
{
    private readonly ConcurrentDictionary<string, User> _users = new();
    private readonly ConcurrentDictionary<string, AuthSession> _sessions = new();
    private readonly object _gate = new();

    public InMemoryAuthRepository()
    {
        var admin = new User
        {
            Username = "admin",
            DisplayName = "System Administrator",
            PasswordHash = AuthService.HashPassword("admin123"),
            Role = UserRole.Admin,
            Active = true
        };
        _users[admin.Id] = admin;
    }

    public User? FindByUsername(string username)
        => _users.Values.FirstOrDefault(u => u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));

    public User? Get(string id) => _users.TryGetValue(id, out var user) ? user : null;

    public IReadOnlyCollection<User> GetAll()
        => _users.Values.ToList();

    public AuthSession? GetSession(string token)
    {
        if (!_sessions.TryGetValue(token, out var session)) return null;
        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            return null;
        }
        return session;
    }

    public AuthSession CreateSession(string userId)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var session = new AuthSession
        {
            Token = token,
            UserId = userId,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(8)
        };
        _sessions[token] = session;
        return session;
    }

    public bool RevokeSession(string token) => _sessions.TryRemove(token, out _);
}
