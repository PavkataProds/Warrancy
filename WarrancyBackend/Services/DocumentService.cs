using DocumentModel = WarrancyBackend.Document.Document;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using WarrancyBackend.Repositories;
using WarrancyBackend.Services;
using WarrancyBackend.Document.Element;

namespace WarrancyBackend.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IBlobStorageService _blobStorageService;
        private readonly IStorageUsageService _storageUsageService;

        public DocumentService(
            IDocumentRepository documentRepository,
            IBlobStorageService blobStorageService,
            IStorageUsageService storageUsageService)
        {
            _documentRepository = documentRepository;
            _blobStorageService = blobStorageService;
            _storageUsageService = storageUsageService;
        }

        // Existing methods
        public Task<DocumentModel?> GetDocumentAsync(Guid id) => _documentRepository.GetByIdAsync(id);
        public Task<IEnumerable<DocumentModel>> GetDocumentsByOwnerAsync(Guid ownerId) => _documentRepository.GetByOwnerIdAsync(ownerId);
        public Task<IEnumerable<T>> GetDocumentsByOwnerAsync<T>(Guid ownerId) where T : DocumentModel => _documentRepository.GetByOwnerIdAsync<T>(ownerId);
        public Task<IEnumerable<DocumentModel>> GetAllDocumentsAsync() => _documentRepository.GetAllAsync();
        public Task AddDocumentAsync(DocumentModel document) => _documentRepository.AddAsync(document);
        public Task UpdateDocumentAsync(DocumentModel document) => _documentRepository.UpdateAsync(document);
        public Task DeleteDocumentAsync(Guid id) => _documentRepository.DeleteAsync(id);

        public async Task DeleteDocumentFullAsync(Guid documentId)
        {
            // Fetch owner before deletion so we can reconcile storage afterwards
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null) return;

            var ownerId = document.OwnerId;

            // 1. Delete blobs and subtract their sizes from the storage counter
            await DeleteDocumentBlobsAsync(documentId);

            // 2. Remove the database record
            await _documentRepository.DeleteAsync(documentId);

            // 3. If the owner now has zero documents, zero out their storage counter
            //    to eliminate any accumulated rounding drift
            var remaining = await _documentRepository.GetByOwnerIdAsync(ownerId);
            if (!remaining.Any())
            {
                await _storageUsageService.ZeroStorageAsync(ownerId);
                Debug.WriteLine($"[Backend] ? Owner {ownerId} has no remaining documents — storage counter reset to 0");
            }
        }

        // Blob cleanup methods
        public async Task DeleteDocumentBlobsAsync(Guid documentId)
        {
            try
            {
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    Debug.WriteLine($"[Backend] DeleteDocumentBlobsAsync: Document not found: {documentId}");
                    return;
                }

                Debug.WriteLine($"[Backend] ??? Cleaning up blobs for document: {documentId} ({document.Title})");

                // Extract all ImageElement URLs
                var imageElements = document.Elements?
                    .OfType<ImageElement>()
                    .Where(e => !string.IsNullOrEmpty(e.ImageUrl))
                    .ToList() ?? new List<ImageElement>();

                // Extract all FileElement URLs
                var fileElements = document.Elements?
                    .OfType<FileElement>()
                    .Where(e => !string.IsNullOrEmpty(e.FileUrl))
                    .ToList() ?? new List<FileElement>();

                var totalFiles = imageElements.Count + fileElements.Count;

                if (totalFiles == 0)
                {
                    Debug.WriteLine($"[Backend] No files to delete for document: {documentId}");
                    return;
                }

                Debug.WriteLine($"[Backend] Found {imageElements.Count} image(s) and {fileElements.Count} file(s) to delete");

                // Delete each image blob
                long totalBytesFreed = 0;

                foreach (var imageElement in imageElements)
                {
                    try
                    {
                        Debug.WriteLine($"[Backend] Deleting image blob: {imageElement.ImageUrl}");
                        var bytes = await _blobStorageService.DeleteFileAsync(imageElement.ImageUrl);
                        totalBytesFreed += bytes;

                        if (bytes > 0)
                        {
                            Debug.WriteLine($"[Backend] ? Image blob deleted successfully");
                        }
                        else
                        {
                            Debug.WriteLine($"[Backend] ?? Image blob deletion returned false (may not exist)");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[Backend] ?? Failed to delete image blob: {ex.Message}");
                        // Continue with other files even if one fails
                    }
                }

                // Delete each file blob
                foreach (var fileElement in fileElements)
                {
                    try
                    {
                        Debug.WriteLine($"[Backend] Deleting file blob: {fileElement.FileUrl}");
                        var bytes = await _blobStorageService.DeleteFileAsync(fileElement.FileUrl);
                        totalBytesFreed += bytes;

                        if (bytes > 0)
                        {
                            Debug.WriteLine($"[Backend] ? File blob deleted successfully");
                        }
                        else
                        {
                            Debug.WriteLine($"[Backend] ?? File blob deletion returned false (may not exist)");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[Backend] ?? Failed to delete file blob: {ex.Message}");
                        // Continue with other files even if one fails
                    }
                }

                // Update the owner's storage counter
                if (totalBytesFreed > 0)
                {
                    await _storageUsageService.SubtractStorageAsync(document.OwnerId, totalBytesFreed);
                    Debug.WriteLine($"[Backend] ? Subtracted {totalBytesFreed} bytes from user {document.OwnerId} storage");
                }

                Debug.WriteLine($"[Backend] ? Blob cleanup completed for document: {documentId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] ? Error in DeleteDocumentBlobsAsync: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                // Don't throw - we don't want blob cleanup errors to prevent document deletion
            }
        }

        public async Task DeleteUserDocumentBlobsAsync(Guid userId)
        {
            try
            {
                var documents = await _documentRepository.GetByOwnerIdAsync(userId);
                var documentList = documents.ToList();

                Debug.WriteLine($"[Backend] ??? Cleaning up blobs for user: {userId}");
                Debug.WriteLine($"[Backend] Found {documentList.Count} document(s)");

                if (documentList.Count == 0)
                {
                    Debug.WriteLine($"[Backend] No documents to cleanup for user: {userId}");
                    return;
                }

                // Delete blobs for each document
                foreach (var document in documentList)
                {
                    await DeleteDocumentBlobsAsync(document.Id);
                }

                Debug.WriteLine($"[Backend] ? All blobs cleaned up for user: {userId}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] ? Error in DeleteUserDocumentBlobsAsync: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                // Don't throw - we don't want blob cleanup errors to prevent user deletion
            }
        }
    }
}
