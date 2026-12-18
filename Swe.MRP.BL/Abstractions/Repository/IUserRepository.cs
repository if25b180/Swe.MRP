using Swe.MRP.BL.Model;

namespace Swe.MRP.BL.Abstractions.Repository;

public interface IUserRepository
{
    void Register(User user);
    string? Login(User user);
    User? GetByName(string name);
    void Remove(int id);
}
