using ChecklistCSharp.Models;

namespace ChecklistCSharp.Services
{
    public interface IUserService
    {
        User? GetUserByCredentials(string email, string password);
        IEnumerable<User> GetAllUsers();
        User? GetUserById(int id);
        User AddUser(User user);
        void UpdateUser(User user);
        void DeleteUser(int id);
        User? GetUserByEmail(string email);
    }
}