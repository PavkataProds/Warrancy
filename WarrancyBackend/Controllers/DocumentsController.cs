using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WarrancyBackend.Document;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Services;
using WarrancyBackend.Repositories;
using System;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;

namespace WarrancyBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _documentService;
        private readonly INotificationRepository _notificationRepository;

        public DocumentsController(IDocumentService documentService, INotificationRepository notificationRepository)
        {
            _documentService = documentService;
            _notificationRepository = notificationRepository;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDocument(Guid id)
        {
            Debug.WriteLine($"[Backend] GET /api/documents/{id}");
            var doc = await _documentService.GetDocumentAsync(id);
            if (doc == null)
            {
                Debug.WriteLine($"[Backend] Document not found: {id}");
                return NotFound();
            }
            Debug.WriteLine($"[Backend] Document found: {doc.Id}, Title: {doc.Title}");
            return Ok(doc);
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserDocuments(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/documents/user/{userId}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            Debug.WriteLine($"[Backend] Found {documents.Count()} documents for user: {userId}");
            return Ok(documents);
        }

        [HttpGet("user/{userId}/summary")]
        public async Task<IActionResult> GetUserDocumentsSummary(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/documents/user/{userId}/summary");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            
            var summary = new
            {
                TotalDocuments = documents.Count(),
                Warranties = documents.OfType<Warranty>().Count(),
                Contracts = documents.OfType<Contract>().Count(),
                Invoices = documents.OfType<Invoice>().Count(),
                Certificates = documents.OfType<Certificate>().Count(),
                DocumentsByType = new
                {
                    Warranties = documents.OfType<Warranty>().Select(w => new { w.Id, w.Title, w.ExpirationDate }).ToList(),
                    Contracts = documents.OfType<Contract>().Select(c => new { c.Id, c.Title, c.EndDate }).ToList(),
                    Invoices = documents.OfType<Invoice>().Select(i => new { i.Id, i.Title, i.DueDate }).ToList(),
                    Certificates = documents.OfType<Certificate>().Select(c => new { c.Id, c.Title, c.ExpirationDate }).ToList()
                }
            };
            
            Debug.WriteLine($"[Backend] Document summary for user {userId}: {summary.TotalDocuments} total documents");
            return Ok(summary);
        }

        [HttpGet("user/{userId}/expiring")]
        public async Task<IActionResult> GetUserExpiringDocuments(Guid userId, [FromQuery] int daysAhead = 30)
        {
            Debug.WriteLine($"[Backend] GET /api/documents/user/{userId}/expiring?daysAhead={daysAhead}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var cutoffDate = DateTime.UtcNow.AddDays(daysAhead);
            
            var expiringWarranties = documents.OfType<Warranty>()
                .Where(w => w.ExpirationDate <= cutoffDate && w.ExpirationDate > DateTime.UtcNow)
                .Select(w => new { 
                    Id = w.Id, 
                    Title = w.Title, 
                    Type = "Warranty", 
                    ExpirationDate = w.ExpirationDate,
                    ProductName = w.ProductName,
                    Category = w.Category
                });
                
            var expiringContracts = documents.OfType<Contract>()
                .Where(c => c.EndDate <= cutoffDate && c.EndDate > DateTime.UtcNow)
                .Select(c => new { 
                    Id = c.Id, 
                    Title = c.Title, 
                    Type = "Contract", 
                    ExpirationDate = c.EndDate,
                    ContractNumber = c.ContractNumber,
                    ContractType = c.ContractType
                });
                
            var expiringCertificates = documents.OfType<Certificate>()
                .Where(c => c.ExpirationDate <= cutoffDate && c.ExpirationDate > DateTime.UtcNow)
                .Select(c => new { 
                    Id = c.Id, 
                    Title = c.Title, 
                    Type = "Certificate", 
                    ExpirationDate = c.ExpirationDate,
                    CertificateNumber = c.CertificateNumber,
                    IssuingAuthority = c.IssuingAuthority
                });

            var allExpiring = expiringWarranties
                .Concat(expiringContracts.Cast<dynamic>())
                .Concat(expiringCertificates.Cast<dynamic>())
                .OrderBy(d => d.ExpirationDate)
                .ToList();

            Debug.WriteLine($"[Backend] Found {allExpiring.Count} documents expiring within {daysAhead} days for user: {userId}");
            return Ok(allExpiring);
        }

        [HttpGet("user/{userId}/recent")]
        public async Task<IActionResult> GetUserRecentDocuments(Guid userId, [FromQuery] int daysBack = 7)
        {
            Debug.WriteLine($"[Backend] GET /api/documents/user/{userId}/recent?daysBack={daysBack}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var cutoffDate = DateTime.UtcNow.AddDays(-daysBack);
            
            var recentDocuments = documents
                .Where(d => d.CreatedAt >= cutoffDate)
                .OrderByDescending(d => d.CreatedAt)
                .Select(d => new
                {
                    Id = d.Id,
                    Title = d.Title,
                    Type = d.GetType().Name,
                    CreatedAt = d.CreatedAt
                })
                .ToList();

            Debug.WriteLine($"[Backend] Found {recentDocuments.Count} recent documents for user: {userId}");
            return Ok(recentDocuments);
        }

        [HttpGet("user/{userId}/search")]
        public async Task<IActionResult> SearchUserDocuments(Guid userId, [FromQuery] string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return BadRequest("Search query is required");
            }

            Debug.WriteLine($"[Backend] GET /api/documents/user/{userId}/search?query={query}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            
            var searchResults = documents
                .Where(d => d.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Select(d => new
                {
                    Id = d.Id,
                    Title = d.Title,
                    Type = d.GetType().Name,
                    CreatedAt = d.CreatedAt,
                    UpdatedAt = d.UpdatedAt
                })
                .OrderByDescending(d => d.UpdatedAt)
                .ToList();

            Debug.WriteLine($"[Backend] Found {searchResults.Count} documents matching query '{query}' for user: {userId}");
            return Ok(searchResults);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            try
            {
                Debug.WriteLine($"[Backend] DELETE /api/documents/{id}");
                var document = await _documentService.GetDocumentAsync(id);
                if (document == null)
                {
                    Debug.WriteLine($"[Backend] Document not found: {id}");
                    return NotFound();
                }

                // Delete blobs, database record, and reconcile storage counter
                await _documentService.DeleteDocumentFullAsync(id);

                Debug.WriteLine($"[Backend] ? Document deleted successfully (including blobs): {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error deleting document: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while deleting the document");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetAllDocuments()
        {
            Debug.WriteLine($"[Backend] GET /api/documents");
            var documents = await _documentService.GetAllDocumentsAsync();
            Debug.WriteLine($"[Backend] Found {documents.Count()} total documents");
            return Ok(documents);
        }

        [HttpPost]
        public async Task<IActionResult> CreateDocument([FromBody] Document.Document document)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/documents");
                Debug.WriteLine($"[Backend] Document Type: {document.GetType().Name}");
                Debug.WriteLine($"[Backend] Title: {document.Title}");
                
                if (document == null)
                {
                    Debug.WriteLine("[Backend] Error: Document is null");
                    return BadRequest("Document cannot be null");
                }

                // Ensure timestamps are set
                document.CreatedAt = DateTime.UtcNow;
                document.UpdatedAt = DateTime.UtcNow;
                
                await _documentService.AddDocumentAsync(document);
                
                Debug.WriteLine($"[Backend] Document created successfully: {document.Id}");
                return CreatedAtAction(nameof(GetDocument), new { id = document.Id }, document);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating document: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] Document.Document document)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/documents/{id}");
                
                if (id != document.Id)
                {
                    Debug.WriteLine("[Backend] Error: ID mismatch");
                    return BadRequest("ID in URL doesn't match document ID");
                }

                var existingDocument = await _documentService.GetDocumentAsync(id);
                if (existingDocument == null)
                {
                    Debug.WriteLine($"[Backend] Document not found: {id}");
                    return NotFound();
                }

                // Preserve original timestamps
                document.CreatedAt = existingDocument.CreatedAt;
                document.UpdatedAt = DateTime.UtcNow;

                // Capture old/new display names before saving
                var oldName = existingDocument is Warranty ew ? ew.ProductName : existingDocument.Title;
                var newName = document is Warranty nw ? nw.ProductName : document.Title;

                await _documentService.UpdateDocumentAsync(document);

                // Update notification messages if the document name changed
                if (!string.IsNullOrEmpty(oldName) && oldName != newName)
                    await _notificationRepository.UpdateDocumentNameInNotificationsAsync(id, oldName, newName);

                Debug.WriteLine($"[Backend] Document updated successfully: {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error updating document: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }
    }
}
