using ChecklistCSharp.Models;

namespace ChecklistCSharp.Services
{
    public class InMemoryUserService : IUserService
    {
        private static List<User> _users =
        [
            new User
            {
                Id = 1,
                Name = "Sample User",
                Email = "sampleuser@example.com",
                Password = "password123",
            },
        ];
        private static int _nextId = 2;

        public User? GetUserByCredentials(string email, string password)
        {
            return _users.FirstOrDefault(u => u.Email == email && u.Password == password);
        }

        public IEnumerable<User> GetAllUsers()
        {
            return _users;
        }

        public User? GetUserById(int id)
        {
            return _users.FirstOrDefault(u => u.Id == id);
        }

        public User AddUser(User user)
        {
            user.Id = _nextId++;
            _users.Add(user);
            return user;
        }

        public void UpdateUser(User updatedUser)
        {
            var existingUser = GetUserById(updatedUser.Id);
            if (existingUser != null)
            {
                existingUser.Name = updatedUser.Name;
                existingUser.Email = updatedUser.Email;
                existingUser.Password = updatedUser.Password;
            }
        }

        public void DeleteUser(int id)
        {
            var user = GetUserById(id);
            if (user != null)
            {
                _users.Remove(user);
            }
        }

        public User? GetUserByEmail(string email)
        {
            return _users.FirstOrDefault(u => u.Email == email);
        }
    }
}
