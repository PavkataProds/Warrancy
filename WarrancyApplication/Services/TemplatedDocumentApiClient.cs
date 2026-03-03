using System.Diagnostics;
using System.Text.Json;
using System.Net;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication.Services;

public class TemplatedDocumentApiClient : BaseApiClient
{
    public TemplatedDocumentApiClient() : base()
    {
    }

    public async Task<Guid?> AddTemplatedDocumentAsync(TemplatedDocument document)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to send templated document:");
            Debug.WriteLine($"[Frontend] Title: {document.Title}");
            Debug.WriteLine($"[Frontend] TemplateName: {document.TemplateName}");
            Debug.WriteLine($"[Frontend] TemplateId: {document.TemplateId}");

            await EnsureAuthenticatedAsync();

            var json = JsonSerializer.Serialize<Document>(document, _jsonOptions);
            Debug.WriteLine($"[Frontend] Serialized JSON: {json}");

            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("api/documents", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var created = JsonSerializer.Deserialize<TemplatedDocument>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Templated document created with ID: {created?.Id}");
                return created?.Id;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in AddTemplatedDocumentAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in AddTemplatedDocumentAsync: {ex.Message}");
            return null;
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException and not HttpRequestException)
        {
            Debug.WriteLine($"[Frontend] Exception in AddTemplatedDocumentAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<List<TemplatedDocument>?> GetUserTemplatedDocumentsAsync(Guid userId)
    {
        try
        {
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/documents/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var allDocuments = JsonSerializer.Deserialize<List<Document>>(responseContent, _jsonOptions);
                var templatedDocs = allDocuments?
                    .OfType<TemplatedDocument>()
                    .ToList() ?? new List<TemplatedDocument>();

                Debug.WriteLine($"[Frontend] Retrieved {templatedDocs.Count} templated documents");
                return templatedDocs;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorizedAsync();
                return new List<TemplatedDocument>();
            }
            else
            {
                return new List<TemplatedDocument>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserTemplatedDocumentsAsync: {ex.Message}");
            return new List<TemplatedDocument>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserTemplatedDocumentsAsync: {ex.Message}");
            return new List<TemplatedDocument>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserTemplatedDocumentsAsync: {ex.Message}");
            return new List<TemplatedDocument>();
        }
    }

    public async Task<bool> UpdateTemplatedDocumentAsync(TemplatedDocument document)
    {
        try
        {
            await EnsureAuthenticatedAsync();

            var json = JsonSerializer.Serialize<Document>(document, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PutAsync($"api/documents/{document.Id}", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Templated document updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (HttpRequestException) { throw; }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in UpdateTemplatedDocumentAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in UpdateTemplatedDocumentAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateTemplatedDocumentAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteTemplatedDocumentAsync(Guid id)
    {
        try
        {
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/documents/{id}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Templated document deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (HttpRequestException) { throw; }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in DeleteTemplatedDocumentAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in DeleteTemplatedDocumentAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteTemplatedDocumentAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}
