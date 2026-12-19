using System.Security.Cryptography;
using System.Text;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.Services;

public sealed class AuthService(IAuthRepository repository)
{
    public LoginResponse? Login(LoginRequest request)
    {
        var user = repository.FindByUsername(request.Username);
        if (user is null || !user.Active || !VerifyPassword(request.Password, user.PasswordHash))
            return null;
        var session = repository.CreateSession(user.Id);
        return new LoginResponse(session.Token, ToDto(user));
    }

    public bool Logout(string token) => repository.RevokeSession(token);

    public UserDto? GetCurrentUser(string token)
    {
        var session = repository.GetSession(token);
        if (session is null) return null;
        var user = repository.Get(session.UserId);
        return user is null || !user.Active ? null : ToDto(user);
    }

    public IReadOnlyCollection<UserDto> GetUsers()
        => repository.GetAll().OrderBy(user => user.DisplayName)
            .Select(ToDto).ToList();

    public UserDto? CreateUser(UserWriteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.DisplayName) ||
            string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 ||
            !Enum.IsDefined(request.Role) || repository.FindByUsername(request.Username) is not null)
            return null;

        var user = new User
        {
            Username = request.Username.Trim(),
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = HashPassword(request.Password),
            Role = request.Role,
            Active = request.Active
        };
        return ToDto(repository.Add(user));
    }

    public UserDto? UpdateUser(string id, UserWriteRequest request)
    {
        var existing = repository.Get(id);
        if (existing is null || string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.DisplayName) || !Enum.IsDefined(request.Role) ||
            (request.Password is not null && request.Password.Length < 8)) return null;
        var duplicate = repository.FindByUsername(request.Username);
        if (duplicate is not null && duplicate.Id != id) return null;
        var updated = existing with
        {
            Username = request.Username.Trim(),
            DisplayName = request.DisplayName.Trim(),
            Role = request.Role,
            Active = request.Active,
            PasswordHash = string.IsNullOrWhiteSpace(request.Password)
                ? existing.PasswordHash
                : HashPassword(request.Password)
        };
        return repository.Update(updated) is null ? null : ToDto(updated);
    }

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, 100_000,
            HashAlgorithmName.SHA256, 32);
        return $"v1:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string stored)
    {
        try
        {
            var parts = stored.Split(':');
            if (parts.Length != 3 || parts[0] != "v1") return false;
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, 100_000,
                HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    private static UserDto ToDto(User user)
        => new(user.Id, user.Username, user.DisplayName, user.Role, user.Active);
}
