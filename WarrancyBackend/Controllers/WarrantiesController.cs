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
    public class WarrantiesController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public WarrantiesController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetWarranty(Guid id)
        {
            Debug.WriteLine($"[Backend] GET /api/warranties/{id}");
            var doc = await _documentService.GetDocumentAsync(id);
            if (doc == null || doc is not Warranty)
            {
                Debug.WriteLine($"[Backend] Warranty not found: {id}");
                return NotFound();
            }
            Debug.WriteLine($"[Backend] Warranty found: {doc.Id}, Title: {doc.Title}");
            return Ok(doc);
        }

        [HttpPost]
        public async Task<IActionResult> AddWarranty([FromBody] Warranty warranty)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/warranties");
                Debug.WriteLine($"[Backend] Received warranty - Title: {warranty.Title}, ProductName: {warranty.ProductName}, " +
                    $"SerialNumber: {warranty.SerialNumber ?? "Not specified"}, Category: {warranty.Category}, " +
                    $"Start Date: {warranty.WarrantyStart:yyyy-MM-dd}, Expiration Date: {warranty.ExpirationDate:yyyy-MM-dd}");
                
                if (warranty.OwnerId == Guid.Empty)
                {
                    Debug.WriteLine("[Backend] Error: OwnerId is empty");
                    return BadRequest("OwnerId is required");
                }

                if (warranty.ExpirationDate <= warranty.WarrantyStart)
                {
                    Debug.WriteLine("[Backend] Error: Expiration date must be after warranty start date");
                    return BadRequest("Expiration date must be after warranty start date");
                }

                await _documentService.AddDocumentAsync(warranty);
                Debug.WriteLine($"[Backend] Warranty created successfully with ID: {warranty.Id}");
                return CreatedAtAction(nameof(GetWarranty), new { id = warranty.Id }, warranty);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating warranty: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while creating the warranty");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateWarranty(Guid id, [FromBody] Warranty warranty)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/warranties/{id}");
                
                if (id != warranty.Id)
                {
                    Debug.WriteLine("[Backend] Error: ID mismatch");
                    return BadRequest("ID in URL doesn't match warranty ID");
                }

                var existingDoc = await _documentService.GetDocumentAsync(id);
                if (existingDoc == null || existingDoc is not Warranty existingWarranty)
                {
                    Debug.WriteLine($"[Backend] Warranty not found: {id}");
                    return NotFound();
                }

                if (warranty.ExpirationDate <= warranty.WarrantyStart)
                {
                    Debug.WriteLine("[Backend] Error: Expiration date must be after warranty start date");
                    return BadRequest("Expiration date must be after warranty start date");
                }

                // Preserve original timestamps
                warranty.CreatedAt = existingWarranty.CreatedAt;
                warranty.UpdatedAt = DateTime.UtcNow;
                
                await _documentService.UpdateDocumentAsync(warranty);
                
                Debug.WriteLine($"[Backend] Warranty updated successfully: {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error updating warranty: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWarranty(Guid id)
        {
            try
            {
                Debug.WriteLine($"[Backend] DELETE /api/warranties/{id}");
                var doc = await _documentService.GetDocumentAsync(id);
                if (doc == null || doc is not Warranty)
                {
                    Debug.WriteLine($"[Backend] Warranty not found: {id}");
                    return NotFound();
                }

                // Delete blob storage files FIRST (before database record)
                Debug.WriteLine($"[Backend] Step 1: Cleaning up blob storage files...");
                await _documentService.DeleteDocumentBlobsAsync(id);
                
                // Then delete database record
                Debug.WriteLine($"[Backend] Step 2: Deleting database record...");
                await _documentService.DeleteDocumentAsync(id);
                
                Debug.WriteLine($"[Backend] ? Warranty deleted successfully (including blobs): {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error deleting warranty: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while deleting the warranty");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserWarranties(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/warranties/user/{userId}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var warranties = documents.OfType<Warranty>().ToList();
            Debug.WriteLine($"[Backend] Found {warranties.Count} warranties for user: {userId}");
            return Ok(warranties);
        }

        [HttpGet("user/{userId}/expiring")]
        public async Task<IActionResult> GetUserExpiringWarranties(Guid userId, [FromQuery] int daysAhead = 30)
        {
            Debug.WriteLine($"[Backend] GET /api/warranties/user/{userId}/expiring?daysAhead={daysAhead}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var expiringWarranties = documents.OfType<Warranty>()
                .Where(w => w.ExpirationDate <= DateTime.UtcNow.AddDays(daysAhead) && 
                           w.ExpirationDate > DateTime.UtcNow)
                .ToList();
            Debug.WriteLine($"[Backend] Found {expiringWarranties.Count} warranties expiring within {daysAhead} days for user: {userId}");
            return Ok(expiringWarranties);
        }
    }
}