using System.Security.Cryptography;
using System.Text;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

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
