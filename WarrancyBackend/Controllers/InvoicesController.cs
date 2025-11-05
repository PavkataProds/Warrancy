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
    public class InvoicesController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public InvoicesController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetInvoice(Guid id)
        {
            Debug.WriteLine($"[Backend] GET /api/invoices/{id}");
            var doc = await _documentService.GetDocumentAsync(id);
            if (doc == null || doc is not Invoice)
            {
                Debug.WriteLine($"[Backend] Invoice not found: {id}");
                return NotFound();
            }
            Debug.WriteLine($"[Backend] Invoice found: {doc.Id}, Title: {doc.Title}");
            return Ok(doc);
        }

        [HttpPost]
        public async Task<IActionResult> AddInvoice([FromBody] Invoice invoice)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/invoices");
                Debug.WriteLine($"[Backend] Received invoice - Title: {invoice.Title}, InvoiceNumber: {invoice.InvoiceNumber}, " +
                    $"SupplierName: {invoice.SupplierName}, CustomerName: {invoice.CustomerName}, " +
                    $"Issue Date: {invoice.IssueDate:yyyy-MM-dd}, Due Date: {invoice.DueDate:yyyy-MM-dd}, Amount: {invoice.TotalAmount} {invoice.Currency}");
                
                if (invoice.OwnerId == Guid.Empty)
                {
                    Debug.WriteLine("[Backend] Error: OwnerId is empty");
                    return BadRequest("OwnerId is required");
                }

                if (invoice.DueDate < invoice.IssueDate)
                {
                    Debug.WriteLine("[Backend] Error: Due date cannot be before issue date");
                    return BadRequest("Due date cannot be before issue date");
                }

                if (invoice.TotalAmount <= 0)
                {
                    Debug.WriteLine("[Backend] Error: Total amount must be greater than zero");
                    return BadRequest("Total amount must be greater than zero");
                }

                if (invoice.TaxAmount.HasValue && invoice.TaxAmount < 0)
                {
                    Debug.WriteLine("[Backend] Error: Tax amount cannot be negative");
                    return BadRequest("Tax amount cannot be negative");
                }

                if (invoice.NetAmount.HasValue && invoice.NetAmount < 0)
                {
                    Debug.WriteLine("[Backend] Error: Net amount cannot be negative");
                    return BadRequest("Net amount cannot be negative");
                }

                // Set default currency if not provided
                if (string.IsNullOrWhiteSpace(invoice.Currency))
                {
                    invoice.Currency = "USD";
                    Debug.WriteLine("[Backend] Currency not specified, defaulting to USD");
                }

                await _documentService.AddDocumentAsync(invoice);
                Debug.WriteLine($"[Backend] Invoice created successfully with ID: {invoice.Id}");
                return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating invoice: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while creating the invoice");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserInvoices(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/invoices/user/{userId}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var invoices = documents.OfType<Invoice>().ToList();
            Debug.WriteLine($"[Backend] Found {invoices.Count} invoices for user: {userId}");
            return Ok(invoices);
        }

        [HttpGet("user/{userId}/overdue")]
        public async Task<IActionResult> GetUserOverdueInvoices(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/invoices/user/{userId}/overdue");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var overdueInvoices = documents.OfType<Invoice>()
                .Where(i => i.DueDate < DateTime.UtcNow && 
                           (string.IsNullOrEmpty(i.Status) || i.Status.ToLower() != "paid"))
                .ToList();
            Debug.WriteLine($"[Backend] Found {overdueInvoices.Count} overdue invoices for user: {userId}");
            return Ok(overdueInvoices);
        }

        [HttpGet("user/{userId}/by-status/{status}")]
        public async Task<IActionResult> GetUserInvoicesByStatus(Guid userId, string status)
        {
            Debug.WriteLine($"[Backend] GET /api/invoices/user/{userId}/by-status/{status}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var invoices = documents.OfType<Invoice>()
                .Where(i => string.Equals(i.Status, status, StringComparison.OrdinalIgnoreCase))
                .ToList();
            Debug.WriteLine($"[Backend] Found {invoices.Count} invoices with status '{status}' for user: {userId}");
            return Ok(invoices);
        }

        [HttpGet("user/{userId}/summary")]
        public async Task<IActionResult> GetUserInvoicesSummary(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/invoices/user/{userId}/summary");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var invoices = documents.OfType<Invoice>().ToList();
            
            var summary = new
            {
                TotalInvoices = invoices.Count,
                TotalAmount = invoices.Sum(i => i.TotalAmount),
                PaidInvoices = invoices.Count(i => string.Equals(i.Status, "paid", StringComparison.OrdinalIgnoreCase)),
                PendingInvoices = invoices.Count(i => string.Equals(i.Status, "pending", StringComparison.OrdinalIgnoreCase)),
                OverdueInvoices = invoices.Count(i => i.DueDate < DateTime.UtcNow && 
                    (string.IsNullOrEmpty(i.Status) || i.Status.ToLower() != "paid")),
                CurrencyBreakdown = invoices.GroupBy(i => i.Currency)
                    .Select(g => new { Currency = g.Key, Count = g.Count(), TotalAmount = g.Sum(i => i.TotalAmount) })
                    .ToList()
            };
            
            Debug.WriteLine($"[Backend] Invoice summary for user {userId}: {summary.TotalInvoices} total invoices");
            return Ok(summary);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInvoice(Guid id, [FromBody] Invoice invoice)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/invoices/{id}");
                
                if (id != invoice.Id)
                {
                    Debug.WriteLine("[Backend] Error: ID mismatch");
                    return BadRequest("ID in URL doesn't match invoice ID");
                }

                var existingDoc = await _documentService.GetDocumentAsync(id);
                if (existingDoc == null || existingDoc is not Invoice existingInvoice)
                {
                    Debug.WriteLine($"[Backend] Invoice not found: {id}");
                    return NotFound();
                }

                if (invoice.DueDate < invoice.IssueDate)
                {
                    Debug.WriteLine("[Backend] Error: Due date cannot be before issue date");
                    return BadRequest("Due date cannot be before issue date");
                }

                if (invoice.TotalAmount <= 0)
                {
                    Debug.WriteLine("[Backend] Error: Total amount must be greater than zero");
                    return BadRequest("Total amount must be greater than zero");
                }

                if (invoice.TaxAmount.HasValue && invoice.TaxAmount < 0)
                {
                    Debug.WriteLine("[Backend] Error: Tax amount cannot be negative");
                    return BadRequest("Tax amount cannot be negative");
                }

                if (invoice.NetAmount.HasValue && invoice.NetAmount < 0)
                {
                    Debug.WriteLine("[Backend] Error: Net amount cannot be negative");
                    return BadRequest("Net amount cannot be negative");
                }

                // Preserve original timestamps
                invoice.CreatedAt = existingInvoice.CreatedAt;
                invoice.UpdatedAt = DateTime.UtcNow;
                
                await _documentService.UpdateDocumentAsync(invoice);
                
                Debug.WriteLine($"[Backend] Invoice updated successfully: {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error updating invoice: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteInvoice(Guid id)
        {
            try
            {
                Debug.WriteLine($"[Backend] DELETE /api/invoices/{id}");
                var doc = await _documentService.GetDocumentAsync(id);
                if (doc == null || doc is not Invoice)
                {
                    Debug.WriteLine($"[Backend] Invoice not found: {id}");
                    return NotFound();
                }

                // Delete blob storage files FIRST (before database record)
                Debug.WriteLine($"[Backend] Step 1: Cleaning up blob storage files...");
                await _documentService.DeleteDocumentBlobsAsync(id);
                
                // Then delete database record
                Debug.WriteLine($"[Backend] Step 2: Deleting database record...");
                await _documentService.DeleteDocumentAsync(id);
                
                Debug.WriteLine($"[Backend] ? Invoice deleted successfully (including blobs): {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error deleting invoice: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while deleting the invoice");
            }
        }
    }
}