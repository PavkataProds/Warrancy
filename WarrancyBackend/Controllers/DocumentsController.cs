using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Services;
using System;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;

namespace WarrancyBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public DocumentsController(IDocumentService documentService)
        {
            _documentService = documentService;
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
            Debug.WriteLine($"[Backend] Found documents for user: {userId}");
            return Ok(documents);
        }

        [HttpPost("warranty")]
        public async Task<IActionResult> AddWarranty([FromBody] Warranty warranty)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/documents/warranty");
                Debug.WriteLine($"[Backend] Received warranty - Title: {warranty.Title}, ProductName: {warranty.ProductName}, " +
                    $"SerialNumber: {warranty.SerialNumber ?? "Not specified"}, Category: {warranty.Category}, " +
                    $"Start Date: {warranty.WarrantyStart:yyyy-MM-dd}, Expiration Date: {warranty.ExpirationDate:yyyy-MM-dd}");
                
                if (warranty.OwnerId == Guid.Empty)
                {
                    Debug.WriteLine("[Backend] Error: OwnerId is empty");
                    return BadRequest("OwnerId is required");
                }

                await _documentService.AddDocumentAsync(warranty);
                Debug.WriteLine($"[Backend] Warranty created successfully with ID: {warranty.Id}");
                return CreatedAtAction(nameof(GetDocument), new { id = warranty.Id }, warranty);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating warranty: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        [HttpGet("user/{userId}/warranties")]
        public async Task<IActionResult> GetUserWarranties(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/documents/user/{userId}/warranties");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var warranties = documents.OfType<Warranty>().ToList();
            Debug.WriteLine($"[Backend] Found {warranties.Count} warranties for user: {userId}");
            return Ok(warranties);
        }
    }
}
