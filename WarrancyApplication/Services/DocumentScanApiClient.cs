using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace WarrancyApplication.Services;

public class DocumentScanApiClient : BaseApiClient
{
    public DocumentScanApiClient() : base()
    {
    }

    /// <summary>
    /// Sends a document image to the backend for OCR scanning via Google Document AI.
    /// </summary>
    /// <param name="imageStream">The image stream to scan</param>
    /// <param name="fileName">The file name</param>
    /// <param name="mimeType">The MIME type (e.g., image/jpeg)</param>
    /// <returns>The scan result with extracted text, or null on failure</returns>
    public async Task<DocumentScanResponse?> ScanDocumentAsync(Stream imageStream, string fileName, string mimeType)
    {
        try
        {
            await EnsureAuthenticatedAsync();

            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(imageStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);
            content.Add(streamContent, "file", fileName);

            Debug.WriteLine($"[DocumentScan] Sending scan request for {fileName} ({mimeType})");

            var response = await _client.PostAsync("api/documentscan/scan", content);

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"[DocumentScan] Scan successful. Response length: {json.Length}");

                var result = JsonSerializer.Deserialize<DocumentScanResponse>(json, _jsonOptions);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"[DocumentScan] Scan failed ({response.StatusCode}): {error}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DocumentScan] Error scanning document: {ex.Message}");
            return null;
        }
    }
}

public class DocumentScanResponse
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
