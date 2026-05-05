using System.Diagnostics;
using System.Net;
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

        HttpResponseMessage response;
        try
        {
            response = await _client.PostAsync("api/documentscan/scan", content);
        }
        catch (TaskCanceledException)
        {
            throw new InvalidOperationException("The scan request took too long. Please try again with a clearer or smaller image.");
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("The scan service is currently unavailable. Please check your connection and try again.");
        }

        var body = await response.Content.ReadAsStringAsync();

        Debug.WriteLine($"[DocumentScan] Response {(int)response.StatusCode}: {body}");

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(GetFriendlyErrorMessage(response.StatusCode, body));
        }

        try
        {
            var result = JsonSerializer.Deserialize<DocumentScanResponse>(body, _jsonOptions)
                ?? throw new InvalidOperationException("The scan service returned an empty response.");

            return result;
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("The scan service returned an invalid response. Please try again.");
        }
    }

    private static string GetFriendlyErrorMessage(HttpStatusCode statusCode, string responseBody)
    {
        var serverMessage = ExtractServerMessage(responseBody);
        var normalized = serverMessage.ToLowerInvariant();

        if (statusCode == HttpStatusCode.RequestEntityTooLarge ||
            normalized.Contains("input document too large") ||
            normalized.Contains("too large") ||
            normalized.Contains("file size exceeds"))
        {
            return "This image is too large to scan. Please crop it or upload a smaller image and try again.";
        }

        if (statusCode == HttpStatusCode.BadRequest)
        {
            if (normalized.Contains("unsupported file type"))
                return "This file type is not supported for scanning. Please upload an image or PDF.";

            if (normalized.Contains("no file provided") || normalized.Contains("empty"))
                return "No valid image was provided for scanning. Please try again.";

            return "The selected image could not be processed. Please try a different image.";
        }

        if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
            return "Your session has expired. Please sign in again and retry scanning.";

        if ((int)statusCode >= 500)
            return "The scan service is temporarily unavailable. Please try again in a few minutes.";

        return "We couldn't scan this document right now. Please try again.";
    }

    private static string ExtractServerMessage(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return string.Empty;

        try
        {
            using var json = JsonDocument.Parse(responseBody);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("error", out var errorProperty))
            {
                return errorProperty.GetString() ?? responseBody;
            }
        }
        catch (JsonException)
        {
            // Some responses can be plain text; fall back to raw body.
        }

        return responseBody;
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
