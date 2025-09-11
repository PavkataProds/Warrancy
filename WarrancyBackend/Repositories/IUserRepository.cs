using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UserModel = WarrancyBackend.User.User;

namespace WarrancyBackend.Repositories
{
    public interface IUserRepository
    {
        Task<UserModel?> GetByIdAsync(Guid id);
        Task<UserModel?> GetByEmailAsync(string email);
        Task<IEnumerable<UserModel>> GetAllAsync();
        Task AddAsync(UserModel user);
        Task UpdateAsync(UserModel user);
        Task DeleteAsync(Guid id);
    }
}
