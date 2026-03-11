using Google.Apis.Auth.OAuth2;
using Google.Cloud.DocumentAI.V1;
using Google.Protobuf;

namespace WarrancyBackend.Services
{
    public class DocumentScanService : IDocumentScanService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DocumentScanService> _logger;

        public DocumentScanService(IConfiguration configuration, ILogger<DocumentScanService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<DocumentScanResult> ScanDocumentAsync(Stream fileStream, string mimeType)
        {
            var projectId = _configuration["GoogleCloud:ProjectId"]
                ?? throw new InvalidOperationException("GoogleCloud:ProjectId is not configured");
            var location = _configuration["GoogleCloud:Location"] ?? "us";
            var processorId = _configuration["GoogleCloud:ProcessorId"]
                ?? throw new InvalidOperationException("GoogleCloud:ProcessorId is not configured");

            _logger.LogInformation("Starting document scan with processor {ProcessorId} in {Location}", processorId, location);

            // Build the processor resource name
            var processorName = ProcessorName.FromProjectLocationProcessor(projectId, location, processorId);

            // Ensure stream is at the beginning
            if (fileStream.CanSeek)
                fileStream.Position = 0;

            // Read the file into bytes
            using var memoryStream = new MemoryStream();
            await fileStream.CopyToAsync(memoryStream);
            var fileBytes = memoryStream.ToArray();

            if (fileBytes.Length == 0)
                throw new ArgumentException("File stream is empty");

            // Normalize MIME type: Document AI accepts specific types
            // Map common variants to the canonical form
            mimeType = NormalizeMimeType(mimeType, fileBytes);

            _logger.LogInformation("Sending {ByteCount} bytes to Document AI as {MimeType}. Processor: {ProcessorName}",
                fileBytes.Length, mimeType, processorName.ToString());

            // Create the Document AI client
            var clientBuilder = new DocumentProcessorServiceClientBuilder();

            // Google Document AI requires a region-specific endpoint for non-US processors
            if (!string.Equals(location, "us", StringComparison.OrdinalIgnoreCase))
            {
                clientBuilder.Endpoint = $"{location}-documentai.googleapis.com";
            }

            var credentialsJson = _configuration["GoogleCloud:CredentialsJson"];
            var credentialsPath = _configuration["GoogleCloud:CredentialsPath"];

            if (!string.IsNullOrEmpty(credentialsJson))
            {
#pragma warning disable CS0618
                clientBuilder.GoogleCredential = GoogleCredential.FromJson(credentialsJson);
#pragma warning restore CS0618
            }
            else if (!string.IsNullOrEmpty(credentialsPath))
            {
#pragma warning disable CS0618
                using var credStream = File.OpenRead(credentialsPath);
                clientBuilder.GoogleCredential = GoogleCredential.FromStream(credStream);
#pragma warning restore CS0618
            }

            var client = await clientBuilder.BuildAsync();

            // Build the processing request.
            // NOTE: The processor must be a "Document OCR" type.
            // Custom Entity Extraction processors require entity_types and will fail.
            var request = new ProcessRequest
            {
                Name = processorName.ToString(),
                SkipHumanReview = true,
                RawDocument = new RawDocument
                {
                    Content = ByteString.CopyFrom(fileBytes),
                    MimeType = mimeType
                }
            };

            // Call Document AI
            var response = await client.ProcessDocumentAsync(request);
            var document = response.Document;

            _logger.LogInformation("Document scan complete. Extracted {CharCount} characters across {PageCount} pages",
                document.Text?.Length ?? 0, document.Pages?.Count ?? 0);

            // Build result
            var result = new DocumentScanResult
            {
                FullText = document.Text ?? string.Empty
            };

            // Extract pages
            if (document.Pages != null)
            {
                foreach (var page in document.Pages)
                {
                    var pageText = ExtractPageText(document.Text, page);
                    result.Pages.Add(new DocumentScanPage
                    {
                        PageNumber = page.PageNumber,
                        Text = pageText
                    });
                }
            }

            // Extract entities (if the processor returns them)
            if (document.Entities != null)
            {
                foreach (var entity in document.Entities)
                {
                    result.Entities.Add(new DocumentScanEntity
                    {
                        Type = entity.Type ?? string.Empty,
                        MentionText = entity.MentionText ?? string.Empty,
                        Confidence = entity.Confidence
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// Detects the actual MIME type from file magic bytes and normalizes it
        /// to a type accepted by Google Document AI.
        /// </summary>
        private string NormalizeMimeType(string declaredMimeType, byte[] fileBytes)
        {
            // Detect actual type from magic bytes to avoid mismatch
            var detectedType = DetectMimeType(fileBytes);
            if (detectedType != null && !string.Equals(detectedType, declaredMimeType, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("MIME type mismatch: declared={DeclaredType}, detected={DetectedType}. Using detected type.",
                    declaredMimeType, detectedType);
                return detectedType;
            }

            // Normalize known variants
            return declaredMimeType.ToLowerInvariant() switch
            {
                "image/jpg" => "image/jpeg",
                _ => declaredMimeType.ToLowerInvariant()
            };
        }

        /// <summary>
        /// Detects MIME type from file magic bytes (header signatures).
        /// </summary>
        private static string? DetectMimeType(byte[] fileBytes)
        {
            if (fileBytes.Length < 4)
                return null;

            // PDF: %PDF
            if (fileBytes[0] == 0x25 && fileBytes[1] == 0x50 && fileBytes[2] == 0x44 && fileBytes[3] == 0x46)
                return "application/pdf";

            // PNG: 0x89 P N G
            if (fileBytes[0] == 0x89 && fileBytes[1] == 0x50 && fileBytes[2] == 0x4E && fileBytes[3] == 0x47)
                return "image/png";

            // JPEG: 0xFF 0xD8 0xFF
            if (fileBytes[0] == 0xFF && fileBytes[1] == 0xD8 && fileBytes[2] == 0xFF)
                return "image/jpeg";

            // GIF: GIF8
            if (fileBytes[0] == 0x47 && fileBytes[1] == 0x49 && fileBytes[2] == 0x46 && fileBytes[3] == 0x38)
                return "image/gif";

            // TIFF: II or MM
            if ((fileBytes[0] == 0x49 && fileBytes[1] == 0x49) || (fileBytes[0] == 0x4D && fileBytes[1] == 0x4D))
                return "image/tiff";

            // BMP: BM
            if (fileBytes[0] == 0x42 && fileBytes[1] == 0x4D)
                return "image/bmp";

            // WebP: RIFF....WEBP
            if (fileBytes.Length >= 12 &&
                fileBytes[0] == 0x52 && fileBytes[1] == 0x49 && fileBytes[2] == 0x46 && fileBytes[3] == 0x46 &&
                fileBytes[8] == 0x57 && fileBytes[9] == 0x45 && fileBytes[10] == 0x42 && fileBytes[11] == 0x50)
                return "image/webp";

            return null;
        }

        /// <summary>
        /// Extracts text content for a specific page using the text anchors.
        /// </summary>
        private static string ExtractPageText(string? fullText, Google.Cloud.DocumentAI.V1.Document.Types.Page page)
        {
            if (string.IsNullOrEmpty(fullText) || page.Layout?.TextAnchor?.TextSegments == null)
                return string.Empty;

            var segments = page.Layout.TextAnchor.TextSegments;
            var parts = new List<string>();

            foreach (var segment in segments)
            {
                var startIndex = (int)segment.StartIndex;
                var endIndex = (int)segment.EndIndex;
                if (endIndex > startIndex && endIndex <= fullText.Length)
                {
                    parts.Add(fullText.Substring(startIndex, endIndex - startIndex));
                }
            }

            return string.Join("", parts);
        }
    }
}
