using UserModel = WarrancyBackend.User.User;
using DocumentModel = WarrancyBackend.Document.Document;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarrancyBackend.Repositories;
using WarrancyBackend.Services;

namespace WarrancyBackend.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IDocumentRepository _documentRepository;

        public UserService(IUserRepository userRepository, IDocumentRepository documentRepository)
        {
            _userRepository = userRepository;
            _documentRepository = documentRepository;
        }

        public Task<UserModel?> GetUserAsync(Guid id) => _userRepository.GetByIdAsync(id);
        public Task<UserModel?> GetUserByEmailAsync(string email) => _userRepository.GetByEmailAsync(email);
        public Task<IEnumerable<UserModel>> GetAllUsersAsync() => _userRepository.GetAllAsync();
        public Task AddUserAsync(UserModel user) => _userRepository.AddAsync(user);
        public Task UpdateUserAsync(UserModel user) => _userRepository.UpdateAsync(user);
        public Task DeleteUserAsync(Guid id) => _userRepository.DeleteAsync(id);
        public Task<IEnumerable<DocumentModel>> GetUserDocumentsAsync(Guid userId) => _documentRepository.GetByOwnerIdAsync(userId);
    }
}
