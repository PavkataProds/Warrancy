using UserModel = WarrancyBackend.User.User;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarrancyBackend.Repositories;
using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Document.Type;

namespace WarrancyBackend.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ConcurrentDictionary<Guid, UserModel> _users = new();

        public Task<UserModel?> GetByIdAsync(Guid id) =>
            Task.FromResult(_users.TryGetValue(id, out var user) ? user : null);

        public Task<UserModel?> GetByEmailAsync(string email) =>
            Task.FromResult(_users.Values.FirstOrDefault(u => u.Email == email));

        public Task<IEnumerable<UserModel>> GetAllAsync() =>
            Task.FromResult(_users.Values.AsEnumerable());

        public Task AddAsync(UserModel user)
        {
            _users[user.Id] = user;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(UserModel user)
        {
            _users[user.Id] = user;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id)
        {
            _users.TryRemove(id, out _);
            return Task.CompletedTask;
        }
    }
}
