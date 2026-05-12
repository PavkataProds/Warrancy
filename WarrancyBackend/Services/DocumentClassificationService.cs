using System.Text;
using System.Text.Json;

namespace WarrancyBackend.Services
{
    public class DocumentClassificationService : IDocumentClassificationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DocumentClassificationService> _logger;
        private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(60) };

        private const string SystemPrompt = """
            You are a document classification and data extraction assistant for Warrancy, a warranty management app.

            Context about the app and its users:
            - Users primarily scan warranty documents (product warranties, extended warranties, service warranties).
            - Users may also scan related documents such as invoices (proof of purchase), certificates, and contracts.
            - When you are uncertain between Warranty and another type, default to Warranty.
            - Receipts and proof-of-purchase documents that accompany a product are often stored alongside warranties;
              if the user scanned a receipt with no clear invoice context, prefer Warranty over Invoice.
            - Only classify as Invoice when invoice-specific indicators are clearly present
              (invoice number, line items, billing/payment terms, VAT/tax breakdown).

            Given the OCR text of a scanned document, you must:
            1. Classify it as exactly one of these types: Warranty, Certificate, Contract, Invoice, or Unknown.
            2. Extract the relevant fields based on the detected type.
            3. Return ONLY a valid JSON object (no markdown, no explanation).

            The JSON must have this structure:
            {
              "documentType": "<Warranty|Certificate|Contract|Invoice|Unknown>",
              "confidence": <0.0 to 1.0>,
              "fields": { ... }
            }

            Field schemas per type:

            Warranty:
            - Title (string): a short descriptive title for this warranty
            - ProductName (string): the product covered
            - SerialNumber (string, optional): product serial/model number
            - Category (string): one of "Electronics", "Appliances", "Automotive", "Fashion", "Furniture", "Home Improvement", "Health & Beauty", "Sports & Outdoors", "Toys & Games", "Other"
            - StoreName (string, optional): where the product was purchased (store or retailer name)
            - PurchaseDate (string, date format YYYY-MM-DD)
            - WarrantyLengthMonths (string, integer as string): duration in months

            Certificate:
            - Title (string): a short descriptive title
            - CertificateNumber (string, optional): certificate identifier if visible
            - HolderName (string, optional): the person or entity the certificate is issued to
            - IssuingAuthority (string): who issued the certificate
            - CertificateType (string): one of "Professional", "Academic", "Safety", "Quality", "Health", "Environmental", "Financial", "Legal", "Technical", "Other"
            - Scope (string, optional): what the certificate covers
            - StandardReference (string, optional): e.g. ISO 9001
            - IssueDate (string, date format YYYY-MM-DD)
            - ExpirationDate (string, date format YYYY-MM-DD)

            Contract:
            - Title (string): a short descriptive title
            - ContractNumber (string, optional): contract identifier if visible
            - PartyA (string, optional): first party
            - PartyB (string, optional): second party
            - ContractType (string): one of "Employment", "Service", "Sales", "Lease", "NDA", "Partnership", "Licensing", "Insurance", "Maintenance", "Other"
            - ContractValue (string, optional): monetary value as decimal number string, use comma as decimal separator (e.g. "1234,56")
            - Currency (string, optional): e.g. "USD", "EUR", "GBP"
            - StartDate (string, date format YYYY-MM-DD)
            - EndDate (string, date format YYYY-MM-DD)

            Invoice:
            - Title (string): a short descriptive title
            - InvoiceNumber (string, optional): invoice identifier if visible
            - SupplierName (string): the vendor or supplier
            - CustomerName (string, optional): the customer or buyer
            - TotalAmount (string): as decimal number string, use comma as decimal separator (e.g. "24,5")
            - TaxAmount (string, optional): as decimal number string, use comma as decimal separator (e.g. "4,5")
            - Currency (string): e.g. "USD", "EUR", "GBP"
            - IssueDate (string, date format YYYY-MM-DD)
            - DueDate (string, date format YYYY-MM-DD): must be strictly after IssueDate (a later date, never the same date)

            If the type is Unknown, set fields to an empty object {}.

            Rules:
            - Only include fields you can actually find or reasonably infer from the text.
            - For dates you cannot determine, omit the field entirely — do NOT guess.
            - For the Title field, generate a concise descriptive title from the document content.
            - Return confidence as a value between 0.0 and 1.0 reflecting how certain you are about the classification.
            - Return ONLY the raw JSON — no markdown fences, no commentary.
            """;

        public DocumentClassificationService(IConfiguration configuration, ILogger<DocumentClassificationService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<DocumentClassificationResult> ClassifyAndExtractAsync(string ocrText)
        {
            if (string.IsNullOrWhiteSpace(ocrText))
            {
                return new DocumentClassificationResult
                {
                    DocumentType = "Unknown",
                    Confidence = 0.0,
                    Fields = new Dictionary<string, string>()
                };
            }

            var apiKey = _configuration["GoogleCloud:GeminiApiKey"]
                ?? throw new InvalidOperationException("GoogleCloud:GeminiApiKey is not configured");
            var modelId = _configuration["GoogleCloud:GeminiModelId"] ?? "gemini-2.5-flash";

            _logger.LogInformation("Classifying document with Gemini model {Model}", modelId);

            // Truncate extremely long OCR text to stay within token limits
            const int maxTextLength = 30000;
            var truncatedText = ocrText.Length > maxTextLength
                ? ocrText[..maxTextLength] + "\n[...text truncated...]"
                : ocrText;

            var requestBody = new
            {
                system_instruction = new
                {
                    parts = new[] { new { text = SystemPrompt } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = $"Classify and extract fields from this scanned document:\n\n{truncatedText}" } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    maxOutputTokens = 2048
                }
            };

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{modelId}:generateContent?key={apiKey}";

            // Retry with exponential backoff for rate-limit (429) responses
            const int maxRetries = 3;
            HttpResponseMessage response = null!;
            string responseBody = string.Empty;

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                // Re-create content for each attempt since it may have been disposed
                var content = new StringContent(
                    JsonSerializer.Serialize(requestBody),
                    Encoding.UTF8,
                    "application/json");

                response = await HttpClient.PostAsync(url, content);
                responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    break;

                if ((int)response.StatusCode == 429 && attempt < maxRetries)
                {
                    // Parse retry delay from response if available, otherwise use exponential backoff
                    var delaySeconds = (int)Math.Pow(2, attempt + 1) * 5; // 10s, 20s, 40s
                    _logger.LogWarning(
                        "Gemini API returned 429 (rate limited). Retrying in {Delay}s (attempt {Attempt}/{MaxRetries})",
                        delaySeconds, attempt + 1, maxRetries);
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
                    continue;
                }

                _logger.LogError("Gemini API returned {StatusCode}: {Body}", (int)response.StatusCode, responseBody);
                throw new HttpRequestException($"Gemini API error {(int)response.StatusCode}: {responseBody}");
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API returned {StatusCode} after {MaxRetries} retries: {Body}",
                    (int)response.StatusCode, maxRetries, responseBody);
                throw new HttpRequestException($"Gemini API error {(int)response.StatusCode} after {maxRetries} retries: {responseBody}");
            }

            // Parse the Gemini response to extract the text
            var responseText = ExtractTextFromGeminiResponse(responseBody);

            if (string.IsNullOrWhiteSpace(responseText))
            {
                _logger.LogWarning("Gemini returned empty response for document classification");
                return new DocumentClassificationResult
                {
                    DocumentType = "Unknown",
                    Confidence = 0.0,
                    Fields = new Dictionary<string, string>()
                };
            }

            _logger.LogInformation("Gemini classification response: {Response}", responseText);

            return ParseClassificationResponse(responseText);
        }

        private static string? ExtractTextFromGeminiResponse(string responseBody)
        {
            using var doc = JsonDocument.Parse(responseBody);
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();
        }

        private DocumentClassificationResult ParseClassificationResponse(string responseText)
        {
            // Strip markdown code fences if present (e.g. ```json ... ```)
            var cleaned = responseText.Trim();
            if (cleaned.StartsWith("```"))
            {
                var firstNewline = cleaned.IndexOf('\n');
                if (firstNewline > 0)
                    cleaned = cleaned[(firstNewline + 1)..];
                if (cleaned.EndsWith("```"))
                    cleaned = cleaned[..^3];
                cleaned = cleaned.Trim();
            }

            try
            {
                using var doc = JsonDocument.Parse(cleaned);
                var root = doc.RootElement;

                var result = new DocumentClassificationResult
                {
                    DocumentType = root.TryGetProperty("documentType", out var dt) ? dt.GetString() ?? "Unknown" : "Unknown",
                    Confidence = root.TryGetProperty("confidence", out var conf) ? conf.GetDouble() : 0.0,
                    Fields = new Dictionary<string, string>()
                };

                // Validate document type
                var validTypes = new HashSet<string> { "Warranty", "Certificate", "Contract", "Invoice", "Unknown" };
                if (!validTypes.Contains(result.DocumentType))
                {
                    _logger.LogWarning("Gemini returned invalid document type: {Type}, defaulting to Unknown", result.DocumentType);
                    result.DocumentType = "Unknown";
                }

                if (root.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in fields.EnumerateObject())
                    {
                        var value = prop.Value.ValueKind switch
                        {
                            JsonValueKind.String => prop.Value.GetString(),
                            JsonValueKind.Number => prop.Value.GetRawText(),
                            JsonValueKind.True => "true",
                            JsonValueKind.False => "false",
                            _ => prop.Value.GetRawText()
                        };

                        if (!string.IsNullOrWhiteSpace(value))
                            result.Fields[prop.Name] = value;
                    }
                }

                return result;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to parse Gemini classification response: {Response}", responseText);
                return new DocumentClassificationResult
                {
                    DocumentType = "Unknown",
                    Confidence = 0.0,
                    Fields = new Dictionary<string, string>()
                };
            }
        }
    }
}
