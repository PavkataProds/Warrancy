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
    public class ContractsController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public ContractsController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetContract(Guid id)
        {
            Debug.WriteLine($"[Backend] GET /api/contracts/{id}");
            var doc = await _documentService.GetDocumentAsync(id);
            if (doc == null || doc is not Contract)
            {
                Debug.WriteLine($"[Backend] Contract not found: {id}");
                return NotFound();
            }
            Debug.WriteLine($"[Backend] Contract found: {doc.Id}, Title: {doc.Title}");
            return Ok(doc);
        }

        [HttpPost]
        public async Task<IActionResult> AddContract([FromBody] Contract contract)
        {
            try
            {
                Debug.WriteLine($"[Backend] POST /api/contracts");
                Debug.WriteLine($"[Backend] Received contract - Title: {contract.Title}, ContractNumber: {contract.ContractNumber}, " +
                    $"ContractType: {contract.ContractType}, PartyA: {contract.PartyA}, PartyB: {contract.PartyB}, " +
                    $"Start Date: {contract.StartDate:yyyy-MM-dd}, End Date: {contract.EndDate:yyyy-MM-dd}");
                
                if (contract.OwnerId == Guid.Empty)
                {
                    Debug.WriteLine("[Backend] Error: OwnerId is empty");
                    return BadRequest("OwnerId is required");
                }

                if (contract.EndDate <= contract.StartDate)
                {
                    Debug.WriteLine("[Backend] Error: End date must be after start date");
                    return BadRequest("End date must be after start date");
                }

                if (contract.ContractValue.HasValue && contract.ContractValue < 0)
                {
                    Debug.WriteLine("[Backend] Error: Contract value cannot be negative");
                    return BadRequest("Contract value cannot be negative");
                }

                await _documentService.AddDocumentAsync(contract);
                Debug.WriteLine($"[Backend] Contract created successfully with ID: {contract.Id}");
                return CreatedAtAction(nameof(GetContract), new { id = contract.Id }, contract);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error creating contract: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while creating the contract");
            }
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserContracts(Guid userId)
        {
            Debug.WriteLine($"[Backend] GET /api/contracts/user/{userId}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var contracts = documents.OfType<Contract>().ToList();
            Debug.WriteLine($"[Backend] Found {contracts.Count} contracts for user: {userId}");
            return Ok(contracts);
        }

        [HttpGet("user/{userId}/expiring")]
        public async Task<IActionResult> GetUserExpiringContracts(Guid userId, [FromQuery] int daysAhead = 30)
        {
            Debug.WriteLine($"[Backend] GET /api/contracts/user/{userId}/expiring?daysAhead={daysAhead}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var expiringContracts = documents.OfType<Contract>()
                .Where(c => c.EndDate <= DateTime.UtcNow.AddDays(daysAhead) && 
                           c.EndDate > DateTime.UtcNow &&
                           (string.IsNullOrEmpty(c.Status) || c.Status.ToLower() == "active"))
                .ToList();
            Debug.WriteLine($"[Backend] Found {expiringContracts.Count} contracts expiring within {daysAhead} days for user: {userId}");
            return Ok(expiringContracts);
        }

        [HttpGet("user/{userId}/by-status/{status}")]
        public async Task<IActionResult> GetUserContractsByStatus(Guid userId, string status)
        {
            Debug.WriteLine($"[Backend] GET /api/contracts/user/{userId}/by-status/{status}");
            var documents = await _documentService.GetDocumentsByOwnerAsync(userId);
            var contracts = documents.OfType<Contract>()
                .Where(c => string.Equals(c.Status, status, StringComparison.OrdinalIgnoreCase))
                .ToList();
            Debug.WriteLine($"[Backend] Found {contracts.Count} contracts with status '{status}' for user: {userId}");
            return Ok(contracts);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateContract(Guid id, [FromBody] Contract contract)
        {
            try
            {
                Debug.WriteLine($"[Backend] PUT /api/contracts/{id}");
                
                if (id != contract.Id)
                {
                    Debug.WriteLine("[Backend] Error: ID mismatch");
                    return BadRequest("ID in URL doesn't match contract ID");
                }

                var existingDoc = await _documentService.GetDocumentAsync(id);
                if (existingDoc == null || existingDoc is not Contract existingContract)
                {
                    Debug.WriteLine($"[Backend] Contract not found: {id}");
                    return NotFound();
                }

                if (contract.EndDate <= contract.StartDate)
                {
                    Debug.WriteLine("[Backend] Error: End date must be after start date");
                    return BadRequest("End date must be after start date");
                }

                if (contract.ContractValue.HasValue && contract.ContractValue < 0)
                {
                    Debug.WriteLine("[Backend] Error: Contract value cannot be negative");
                    return BadRequest("Contract value cannot be negative");
                }

                // Preserve original timestamps
                contract.CreatedAt = existingContract.CreatedAt;
                contract.UpdatedAt = DateTime.UtcNow;
                
                await _documentService.UpdateDocumentAsync(contract);
                
                Debug.WriteLine($"[Backend] Contract updated successfully: {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error updating contract: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[Backend] Inner exception: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteContract(Guid id)
        {
            try
            {
                Debug.WriteLine($"[Backend] DELETE /api/contracts/{id}");
                var doc = await _documentService.GetDocumentAsync(id);
                if (doc == null || doc is not Contract)
                {
                    Debug.WriteLine($"[Backend] Contract not found: {id}");
                    return NotFound();
                }

                // Delete blob storage files FIRST (before database record)
                Debug.WriteLine($"[Backend] Step 1: Cleaning up blob storage files...");
                await _documentService.DeleteDocumentBlobsAsync(id);
                
                // Then delete database record
                Debug.WriteLine($"[Backend] Step 2: Deleting database record...");
                await _documentService.DeleteDocumentAsync(id);
                
                Debug.WriteLine($"[Backend] ? Contract deleted successfully (including blobs): {id}");
                return NoContent();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Backend] Error deleting contract: {ex.Message}");
                Debug.WriteLine($"[Backend] Stack trace: {ex.StackTrace}");
                return StatusCode(500, "An error occurred while deleting the contract");
            }
        }
    }
}