using DocumentModel = WarrancyBackend.Document.Document;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WarrancyBackend.Repositories;
using WarrancyBackend.Services;

namespace WarrancyBackend.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;

        public DocumentService(IDocumentRepository documentRepository)
        {
            _documentRepository = documentRepository;
        }

        public Task<DocumentModel?> GetDocumentAsync(Guid id) => _documentRepository.GetByIdAsync(id);
        public Task<IEnumerable<DocumentModel>> GetDocumentsByOwnerAsync(Guid ownerId) => _documentRepository.GetByOwnerIdAsync(ownerId);
        public Task<IEnumerable<DocumentModel>> GetAllDocumentsAsync() => _documentRepository.GetAllAsync();
        public Task AddDocumentAsync(DocumentModel document) => _documentRepository.AddAsync(document);
        public Task UpdateDocumentAsync(DocumentModel document) => _documentRepository.UpdateAsync(document);
        public Task DeleteDocumentAsync(Guid id) => _documentRepository.DeleteAsync(id);
    }
}
