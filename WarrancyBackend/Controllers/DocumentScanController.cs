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
        private readonly IDocumentClassificationService _classificationService;
        private readonly ILogger<DocumentScanController> _logger;

        private static readonly string[] AllowedMimeTypes =
        {
            "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp",
            "image/tiff", "application/pdf"
        };

        private const long MaxFileSize = 20 * 1024 * 1024; // 20 MB (Document AI limit)

        public DocumentScanController(IDocumentScanService scanService, IDocumentClassificationService classificationService, ILogger<DocumentScanController> logger)
        {
            _scanService = scanService;
            _classificationService = classificationService;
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
                var ocrResult = await _scanService.ScanDocumentAsync(stream, mimeType);

                // Step 2: Classify the document and extract fields using Gemini
                DocumentClassificationResult? classification = null;
                if (!string.IsNullOrWhiteSpace(ocrResult.FullText))
                {
                    try
                    {
                        classification = await _classificationService.ClassifyAndExtractAsync(ocrResult.FullText);
                        _logger.LogInformation("Document classified as {Type} with confidence {Confidence}",
                            classification.DocumentType, classification.Confidence);
                    }
                    catch (Exception classEx)
                    {
                        _logger.LogWarning(classEx, "Classification failed, returning OCR results only");
                    }
                }

                return Ok(new ScanResponse
                {
                    FullText = ocrResult.FullText,
                    DocumentType = classification?.DocumentType ?? "Unknown",
                    ClassificationConfidence = classification?.Confidence ?? 0.0,
                    Fields = classification?.Fields ?? new Dictionary<string, string>(),
                    Pages = ocrResult.Pages.Select(p => new ScanPageResponse
                    {
                        PageNumber = p.PageNumber,
                        Text = p.Text
                    }).ToList(),
                    Entities = ocrResult.Entities.Select(e => new ScanEntityResponse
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
                var detail = ex.Message;
                return StatusCode(500, new { error = detail });
            }
        }
    }

    public class ScanResponse
    {
        public string FullText { get; set; } = string.Empty;
        public string DocumentType { get; set; } = "Unknown";
        public double ClassificationConfidence { get; set; }
        public Dictionary<string, string> Fields { get; set; } = new();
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
