using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IAuthRepository
{
    User? FindByUsername(string username);
    User? Get(string id);
    AuthSession? GetSession(string token);
    AuthSession CreateSession(string userId);
    bool RevokeSession(string token);
    IReadOnlyCollection<User> GetAll();
    User Add(User user);
    User? Update(User user);
}
