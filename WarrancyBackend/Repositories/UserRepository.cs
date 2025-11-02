using UserModel = WarrancyBackend.User.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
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
            // CRITICAL FIX: Detach any existing tracked entity with the same ID
            var existingEntry = _context.ChangeTracker.Entries<UserModel>()
                .FirstOrDefault(e => e.Entity.Id == user.Id);
            
            if (existingEntry != null)
            {
                existingEntry.State = EntityState.Detached;
                Debug.WriteLine($"[Backend] Detached existing user entity: {user.Id}");
            }

            // Now attach and mark as modified
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
            
            Debug.WriteLine($"[Backend] User {user.Id} updated successfully");
        }

        public async Task DeleteAsync(Guid id)
        {
            // Include documents for cascade delete verification
            var user = await _context.Users
                .Include(u => u.Documents)
                .FirstOrDefaultAsync(u => u.Id == id);
            
            if (user != null)
            {
                if (user.Documents.Any())
                {
                    Debug.WriteLine($"[Backend] Deleting user {id} with {user.Documents.Count} documents (cascade delete)");
                }
                
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                
                Debug.WriteLine($"[Backend] User {id} deleted successfully");
            }
        }
    }
}
