using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UserModel = WarrancyBackend.User.User;
using DocumentModel = WarrancyBackend.Document.Document;

namespace WarrancyBackend.Services
{
    public interface IUserService
    {
        Task<UserModel?> GetUserAsync(Guid id);
        Task<UserModel?> GetUserByEmailAsync(string email);
        Task<IEnumerable<UserModel>> GetAllUsersAsync();
        Task AddUserAsync(UserModel user);
        Task UpdateUserAsync(UserModel user);
        Task DeleteUserAsync(Guid id);
        Task<IEnumerable<DocumentModel>> GetUserDocumentsAsync(Guid userId);
    }
}
