using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
    private readonly string? _sessionStorePath;
    private readonly string? _userStorePath;

    public InMemoryAuthRepository(string? sessionStorePath = null)
    {
        _sessionStorePath = sessionStorePath;
        _userStorePath = string.IsNullOrWhiteSpace(sessionStorePath) ? null : $"{sessionStorePath}.users";
        var admin = new User
        {
            Id = "system-admin",
            Username = "admin",
            DisplayName = "System Administrator",
            PasswordHash = AuthService.HashPassword("admin123"),
            Role = UserRole.Admin,
            Active = true
        };
        _users[admin.Id] = admin;
        LoadUsers();
        LoadSessions();
    }

    public User? FindByUsername(string username)
        => _users.Values.FirstOrDefault(u => u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));

    public User? Get(string id) => _users.TryGetValue(id, out var user) ? user : null;

    public IReadOnlyCollection<User> GetAll()
        => _users.Values.ToList();

    public User Add(User user)
    {
        lock (_gate)
        {
            _users[user.Id] = user;
            PersistUsers();
            return user;
        }
    }

    public User? Update(User user)
    {
        lock (_gate)
        {
            if (!_users.ContainsKey(user.Id)) return null;
            _users[user.Id] = user;
            PersistUsers();
            return user;
        }
    }

    public AuthSession? GetSession(string token)
    {
        var tokenHash = HashToken(token);
        if (!_sessions.TryGetValue(tokenHash, out var session)) return null;
        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(tokenHash, out _);
            PersistSessions();
            return null;
        }
        return session;
    }

    public AuthSession CreateSession(string userId)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var session = new AuthSession
        {
            Token = HashToken(token),
            UserId = userId,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(8)
        };
        _sessions[session.Token] = session;
        PersistSessions();
        return session with { Token = token };
    }

    public bool RevokeSession(string token)
    {
        var removed = _sessions.TryRemove(HashToken(token), out _);
        if (removed) PersistSessions();
        return removed;
    }

    private void LoadSessions()
    {
        if (string.IsNullOrWhiteSpace(_sessionStorePath) || !File.Exists(_sessionStorePath)) return;
        try
        {
            var stored = JsonSerializer.Deserialize<List<AuthSession>>(File.ReadAllText(_sessionStorePath)) ?? [];
            foreach (var session in stored)
            {
                if (session.ExpiresAt > DateTimeOffset.UtcNow && _users.ContainsKey(session.UserId))
                    _sessions[session.Token] = session;
            }
            PersistSessions();
        }
        catch (JsonException)
        {
            File.Move(_sessionStorePath, $"{_sessionStorePath}.corrupt-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}", true);
        }
    }

    private void LoadUsers()
    {
        if (string.IsNullOrWhiteSpace(_userStorePath) || !File.Exists(_userStorePath)) return;
        try
        {
            var stored = JsonSerializer.Deserialize<List<User>>(File.ReadAllText(_userStorePath)) ?? [];
            foreach (var user in stored)
                if (!string.IsNullOrWhiteSpace(user.Id) && !string.IsNullOrWhiteSpace(user.Username))
                    _users[user.Id] = user;
        }
        catch (JsonException)
        {
            File.Move(_userStorePath, $"{_userStorePath}.corrupt-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}", true);
        }
    }

    private void PersistUsers()
    {
        if (string.IsNullOrWhiteSpace(_userStorePath)) return;
        var directory = Path.GetDirectoryName(_userStorePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temporaryPath = $"{_userStorePath}.tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(_users.Values.ToArray()));
        File.Move(temporaryPath, _userStorePath, true);
    }

    private void PersistSessions()
    {
        if (string.IsNullOrWhiteSpace(_sessionStorePath)) return;
        lock (_gate)
        {
            var directory = Path.GetDirectoryName(_sessionStorePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            var stored = _sessions.Values
                .Where(session => session.ExpiresAt > DateTimeOffset.UtcNow)
                .ToArray();
            var temporaryPath = $"{_sessionStorePath}.tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(stored));
            File.Move(temporaryPath, _sessionStorePath, true);
        }
    }

    private static string HashToken(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
