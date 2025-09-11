using DocumentModel = WarrancyBackend.Document.Document;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WarrancyBackend.Repositories;

namespace WarrancyBackend.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly ConcurrentDictionary<Guid, DocumentModel> _documents = new();

        public Task<DocumentModel?> GetByIdAsync(Guid id) =>
            Task.FromResult(_documents.TryGetValue(id, out var doc) ? doc : null);

        public Task<IEnumerable<DocumentModel>> GetByOwnerIdAsync(Guid ownerId) =>
            Task.FromResult(_documents.Values.Where(d => d.OwnerId == ownerId));

        public Task<IEnumerable<DocumentModel>> GetAllAsync() =>
            Task.FromResult(_documents.Values.AsEnumerable());

        public Task AddAsync(DocumentModel document)
        {
            _documents[document.Id] = document;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(DocumentModel document)
        {
            _documents[document.Id] = document;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id)
        {
            _documents.TryRemove(id, out _);
            return Task.CompletedTask;
        }
    }
}
