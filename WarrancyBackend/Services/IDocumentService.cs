using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DocumentModel = WarrancyBackend.Document.Document;

namespace WarrancyBackend.Services
{
    public interface IDocumentService
    {
        Task<DocumentModel?> GetDocumentAsync(Guid id);
        Task<IEnumerable<DocumentModel>> GetDocumentsByOwnerAsync(Guid ownerId);
        Task<IEnumerable<DocumentModel>> GetAllDocumentsAsync();
        Task AddDocumentAsync(DocumentModel document);
        Task UpdateDocumentAsync(DocumentModel document);
        Task DeleteDocumentAsync(Guid id);
    }
}
