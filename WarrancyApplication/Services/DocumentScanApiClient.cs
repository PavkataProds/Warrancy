using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace WarrancyApplication.Services;

public class DocumentScanApiClient : BaseApiClient
{
    public DocumentScanApiClient() : base()
    {
        // Document AI can take longer than standard API calls
        _client.Timeout = TimeSpan.FromSeconds(60);
    }

    /// <summary>
    /// Sends a document image to the backend for OCR scanning via Google Document AI.
    /// Returns the scan result on success, or throws an exception with a user-readable message on failure.
    /// </summary>
    public async Task<DocumentScanResponse> ScanDocumentAsync(Stream imageStream, string fileName, string mimeType)
    {
        await EnsureAuthenticatedAsync();

        // Ensure stream is at the beginning
        if (imageStream.CanSeek)
            imageStream.Position = 0;

        using var content = new MultipartFormDataContent();
        var streamContent = new StreamContent(imageStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);
        content.Add(streamContent, "file", fileName);

        Debug.WriteLine($"[DocumentScan] Sending scan request for {fileName} ({mimeType}, {imageStream.Length} bytes)");

        var response = await _client.PostAsync("api/documentscan/scan", content);
        var body = await response.Content.ReadAsStringAsync();

        Debug.WriteLine($"[DocumentScan] Response {(int)response.StatusCode}: {body}");

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Scan API returned {(int)response.StatusCode}: {body}");
        }

        var result = JsonSerializer.Deserialize<DocumentScanResponse>(body, _jsonOptions)
            ?? throw new InvalidOperationException("Received empty response from scan API.");

        return result;
    }
}

public class DocumentScanResponse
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
