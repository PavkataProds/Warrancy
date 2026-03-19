using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DocumentModel = WarrancyBackend.Document.Document;

namespace WarrancyBackend.Repositories
{
    public interface IDocumentRepository
    {
        Task<DocumentModel?> GetByIdAsync(Guid id);
        Task<IEnumerable<DocumentModel>> GetByOwnerIdAsync(Guid ownerId);
        Task<IEnumerable<T>> GetByOwnerIdAsync<T>(Guid ownerId) where T : DocumentModel;
        Task<IEnumerable<DocumentModel>> GetAllAsync();
        Task AddAsync(DocumentModel document);
        Task UpdateAsync(DocumentModel document);
        Task DeleteAsync(Guid id);
    }
}
