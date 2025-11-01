using UserModel = WarrancyBackend.User.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WarrancyBackend.Data;

namespace WarrancyBackend.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly WarrancyDbContext _context;

        public UserRepository(WarrancyDbContext context)
        {
            _context = context;
        }

        public async Task<UserModel?> GetByIdAsync(Guid id) =>
            await _context.Users
                .Include(u => u.Documents)
                .FirstOrDefaultAsync(u => u.Id == id);

        public async Task<UserModel?> GetByEmailAsync(string email) =>
            await _context.Users
                .Include(u => u.Documents)
                .FirstOrDefaultAsync(u => u.Email == email);

        public async Task<IEnumerable<UserModel>> GetAllAsync() =>
            await _context.Users
                .Include(u => u.Documents)
                .ToListAsync();

        public async Task AddAsync(UserModel user)
        {
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(UserModel user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }
        }
    }
}
