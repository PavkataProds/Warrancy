using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WarrancyBackend.Document;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Services;
using System;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;

namespace WarrancyBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CertificatesController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public CertificatesController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCertificate(Guid id)
        {
            Debug.WriteLine($"[Backend] GET /api/certificates/{id}");
            var doc = await _documentService.GetDocumentAsync(id);
            if (doc == null || doc is not Certificate)
            {
                Debug.WriteLine($"[Backend] Certificate not found: {id}");
                return NotFound();
            }
            Debug.WriteLine($"[Backend] Certificate found: {doc.Id}, Title: {doc.Title}");
            return Ok(doc);
        }

        [HttpPost]
        public async Task<IActionResult> AddCertificate([FromBody] Certificate certificate)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/certificates");
                Debug.WriteLine($"[Backend] Received certificate - Title: {certificate.Title}, CertificateNumber: {certificate.CertificateNumber}, " +
                    $"CertificateType: {certificate.CertificateType}, HolderName: {certificate.HolderName}, IssuingAuthority: {certificate.IssuingAuthority}, " +
                    $"Issue Date: {certificate.IssueDate:yyyy-MM-dd}, Expiration Date: {certificate.ExpirationDate:yyyy-MM-dd}");
                
                if (certificate.OwnerId == Guid.Empty)
                {
                    Debug.WriteLine("[Backend] Error: OwnerId is empty");
                    return BadRequest("OwnerId is required");
                }

                if (certificate.ExpirationDate <= certificate.IssueDate)
                {
                    Debug.WriteLine("[Backend] Error: Expiration date must be after issue date");
                    return BadRequest("Expiration date must be after issue date");
                }

                await _documentService.AddDocumentAsync(certificate);
                Debug.WriteLine($"[Backend] Certificate created successfully with ID: {certificate.Id}");
                return CreatedAtAction(nameof(GetCertificate), new { id = certificate.Id }, certificate);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating certificate: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while creating the certificate");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserCertificates(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/certificates/user/{userId}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var certificates = documents.OfType<Certificate>().ToList();
            Debug.WriteLine($"[Backend] Found {certificates.Count} certificates for user: {userId}");
            return Ok(certificates);
        }

        [HttpGet("user/{userId}/expiring")]
        public async Task<IActionResult> GetUserExpiringCertificates(Guid userId, [FromQuery] int daysAhead = 30)
        {
            Debug.WriteLine($"[Backend] GET /api/certificates/user/{userId}/expiring?daysAhead={daysAhead}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var expiringCertificates = documents.OfType<Certificate>()
                .Where(c => c.ExpirationDate <= DateTime.UtcNow.AddDays(daysAhead) && 
                           c.ExpirationDate > DateTime.UtcNow &&
                           (string.IsNullOrEmpty(c.Status) || c.Status.ToLower() == "active"))
                .ToList();
            Debug.WriteLine($"[Backend] Found {expiringCertificates.Count} certificates expiring within {daysAhead} days for user: {userId}");
            return Ok(expiringCertificates);
        }

        [HttpGet("user/{userId}/by-status/{status}")]
        public async Task<IActionResult> GetUserCertificatesByStatus(Guid userId, string status)
        {
            Debug.WriteLine($"[Backend] GET /api/certificates/user/{userId}/by-status/{status}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var certificates = documents.OfType<Certificate>()
                .Where(c => string.Equals(c.Status, status, StringComparison.OrdinalIgnoreCase))
                .ToList();
            Debug.WriteLine($"[Backend] Found {certificates.Count} certificates with status '{status}' for user: {userId}");
            return Ok(certificates);
        }

        [HttpGet("user/{userId}/by-type/{type}")]
        public async Task<IActionResult> GetUserCertificatesByType(Guid userId, string type)
        {
            Debug.WriteLine($"[Backend] GET /api/certificates/user/{userId}/by-type/{type}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var certificates = documents.OfType<Certificate>()
                .Where(c => string.Equals(c.CertificateType, type, StringComparison.OrdinalIgnoreCase))
                .ToList();
            Debug.WriteLine($"[Backend] Found {certificates.Count} certificates of type '{type}' for user: {userId}");
            return Ok(certificates);
        }

        [HttpGet("user/{userId}/by-authority/{authority}")]
        public async Task<IActionResult> GetUserCertificatesByAuthority(Guid userId, string authority)
        {
            Debug.WriteLine($"[Backend] GET /api/certificates/user/{userId}/by-authority/{authority}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var certificates = documents.OfType<Certificate>()
                .Where(c => c.IssuingAuthority.Contains(authority, StringComparison.OrdinalIgnoreCase))
                .ToList();
            Debug.WriteLine($"[Backend] Found {certificates.Count} certificates from authority containing '{authority}' for user: {userId}");
            return Ok(certificates);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCertificate(Guid id, [FromBody] Certificate certificate)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/certificates/{id}");
                
                if (id != certificate.Id)
                {
                    Debug.WriteLine("[Backend] Error: ID mismatch");
                    return BadRequest("ID in URL doesn't match certificate ID");
                }

                var existingDoc = await _documentService.GetDocumentAsync(id);
                if (existingDoc == null || existingDoc is not Certificate existingCertificate)
                {
                    Debug.WriteLine($"[Backend] Certificate not found: {id}");
                    return NotFound();
                }

                if (certificate.ExpirationDate <= certificate.IssueDate)
                {
                    Debug.WriteLine("[Backend] Error: Expiration date must be after issue date");
                    return BadRequest("Expiration date must be after issue date");
                }

                // Preserve original timestamps
                certificate.CreatedAt = existingCertificate.CreatedAt;
                certificate.UpdatedAt = DateTime.UtcNow;
                
                await _documentService.UpdateDocumentAsync(certificate);
                
                Debug.WriteLine($"[Backend] Certificate updated successfully: {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error updating certificate: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCertificate(Guid id)
        {
            try
            {
                Debug.WriteLine($"[Backend] DELETE /api/certificates/{id}");
                var doc = await _documentService.GetDocumentAsync(id);
                if (doc == null || doc is not Certificate)
                {
                    Debug.WriteLine($"[Backend] Certificate not found: {id}");
                    return NotFound();
                }

                // Delete blob storage files FIRST (before database record)
                Debug.WriteLine($"[Backend] Step 1: Cleaning up blob storage files...");
                await _documentService.DeleteDocumentBlobsAsync(id);
                
                // Then delete database record
                Debug.WriteLine($"[Backend] Step 2: Deleting database record...");
                await _documentService.DeleteDocumentAsync(id);
                
                Debug.WriteLine($"[Backend] ? Certificate deleted successfully (including blobs): {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error deleting certificate: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while deleting the certificate");
            }
        }
    }
}