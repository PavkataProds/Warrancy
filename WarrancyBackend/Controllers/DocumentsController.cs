using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Services;
using System;
using System.Threading.Tasks;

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
            var doc = await _documentService.GetDocumentAsync(id);
            if (doc == null) return NotFound();
            return Ok(doc);
        }

        [HttpPost("warranty")]
        public async Task<IActionResult> AddWarranty([FromBody] Warranty warranty)
        {
            await _documentService.AddDocumentAsync(warranty);
            return CreatedAtAction(nameof(GetDocument), new { id = warranty.Id }, warranty);
        }
    }
}
