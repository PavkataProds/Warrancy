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
        Task<IEnumerable<T>> GetDocumentsByOwnerAsync<T>(Guid ownerId) where T : DocumentModel;
        Task<IEnumerable<DocumentModel>> GetAllDocumentsAsync();
        Task AddDocumentAsync(DocumentModel document);
        Task UpdateDocumentAsync(DocumentModel document);
        Task DeleteDocumentAsync(Guid id);

        /// <summary>
        /// Delete blobs, remove the database record, and zero the owner's storage counter
        /// if they have no remaining documents. Use this instead of calling
        /// DeleteDocumentBlobsAsync + DeleteDocumentAsync separately.
        /// </summary>
        Task DeleteDocumentFullAsync(Guid documentId);

        /// <summary>
        /// Delete all blob storage files associated with a document
        /// </summary>
        Task DeleteDocumentBlobsAsync(Guid documentId);
        
        /// <summary>
        /// Delete all blob storage files for all user documents
        /// </summary>
        Task DeleteUserDocumentBlobsAsync(Guid userId);
    }
}
