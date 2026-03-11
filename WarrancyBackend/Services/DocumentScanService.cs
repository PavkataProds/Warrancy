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

            // Read the file into bytes
            using var memoryStream = new MemoryStream();
            await fileStream.CopyToAsync(memoryStream);
            var fileBytes = memoryStream.ToArray();

            if (fileBytes.Length == 0)
                throw new ArgumentException("File stream is empty");

            // Create the Document AI client
            // Priority: 1) CredentialsJson (inline JSON, used in Azure App Settings)
            //           2) CredentialsPath (local file path, used in development)
            //           3) GOOGLE_APPLICATION_CREDENTIALS env var (automatic fallback)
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
#pragma warning disable CS0618 // GoogleCredential.FromJson is compatible with .NET 8
                clientBuilder.GoogleCredential = GoogleCredential.FromJson(credentialsJson);
#pragma warning restore CS0618
            }
            else if (!string.IsNullOrEmpty(credentialsPath))
            {
#pragma warning disable CS0618 // GoogleCredential.FromStream is compatible with .NET 8
                using var credStream = File.OpenRead(credentialsPath);
                clientBuilder.GoogleCredential = GoogleCredential.FromStream(credStream);
#pragma warning restore CS0618
            }

            var client = await clientBuilder.BuildAsync();

            // Build the processing request
            var request = new ProcessRequest
            {
                Name = processorName.ToString(),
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
