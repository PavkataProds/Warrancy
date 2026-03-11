using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Services;

namespace WarrancyBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DocumentScanController : ControllerBase
    {
        private readonly IDocumentScanService _scanService;
        private readonly ILogger<DocumentScanController> _logger;

        private static readonly string[] AllowedMimeTypes =
        {
            "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp",
            "image/tiff", "application/pdf"
        };

        private const long MaxFileSize = 20 * 1024 * 1024; // 20 MB (Document AI limit)

        public DocumentScanController(IDocumentScanService scanService, ILogger<DocumentScanController> logger)
        {
            _scanService = scanService;
            _logger = logger;
        }

        /// <summary>
        /// Scans a document image using Google Cloud Document AI and returns extracted text.
        /// </summary>
        [HttpPost("scan")]
        [ProducesResponseType(typeof(ScanResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [RequestSizeLimit(20 * 1024 * 1024)]
        public async Task<ActionResult<ScanResponse>> ScanDocument(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file provided." });

            if (file.Length > MaxFileSize)
                return BadRequest(new { error = $"File size exceeds maximum of {MaxFileSize / 1024 / 1024}MB." });

            var mimeType = file.ContentType.ToLowerInvariant();
            if (!AllowedMimeTypes.Contains(mimeType))
                return BadRequest(new { error = "Unsupported file type. Allowed: JPEG, PNG, GIF, WebP, TIFF, PDF." });

            try
            {
                _logger.LogInformation("Scanning document: {FileName} ({MimeType}, {Size} bytes)",
                    file.FileName, mimeType, file.Length);

                using var stream = file.OpenReadStream();
                var result = await _scanService.ScanDocumentAsync(stream, mimeType);

                return Ok(new ScanResponse
                {
                    FullText = result.FullText,
                    Pages = result.Pages.Select(p => new ScanPageResponse
                    {
                        PageNumber = p.PageNumber,
                        Text = p.Text
                    }).ToList(),
                    Entities = result.Entities.Select(e => new ScanEntityResponse
                    {
                        Type = e.Type,
                        MentionText = e.MentionText,
                        Confidence = e.Confidence
                    }).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error scanning document {FileName}: {Message}", file.FileName, ex.Message);
                // Include the real error in development to make debugging easier
                var detail = _logger.IsEnabled(LogLevel.Debug) ? ex.Message : "An error occurred while scanning the document.";
                return StatusCode(500, new { error = detail });
            }
        }
    }

    public class ScanResponse
    {
        public string FullText { get; set; } = string.Empty;
        public List<ScanPageResponse> Pages { get; set; } = new();
        public List<ScanEntityResponse> Entities { get; set; } = new();
    }

    public class ScanPageResponse
    {
        public int PageNumber { get; set; }
        public string Text { get; set; } = string.Empty;
    }

    public class ScanEntityResponse
    {
        public string Type { get; set; } = string.Empty;
        public string MentionText { get; set; } = string.Empty;
        public float Confidence { get; set; }
    }
}
