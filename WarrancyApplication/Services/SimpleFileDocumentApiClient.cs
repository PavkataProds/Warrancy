using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication.Services;

public class SimpleFileDocumentApiClient : BaseApiClient
{
    public SimpleFileDocumentApiClient() : base()
    {
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            await EnsureAuthenticatedAsync();
            // Test using the generic documents endpoint
            var response = await _client.GetAsync("api/documents/user/00000000-0000-0000-0000-000000000000");
            return response.StatusCode != HttpStatusCode.NotFound;
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Connection test cancelled: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Connection test operation cancelled: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Connection test failed: {ex.Message}");
            return false;
        }
    }

    public async Task<Guid?> AddSimpleFileDocumentAsync(SimpleFileDocument fileDocument)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to send file document:");
            Debug.WriteLine($"[Frontend] Title: {fileDocument.Title}");
            Debug.WriteLine($"[Frontend] Category: {fileDocument.Category}");
            Debug.WriteLine($"[Frontend] File Elements: {fileDocument.Elements?.Count ?? 0}");

            await EnsureAuthenticatedAsync();

            var connectionTest = await TestConnectionAsync();
            if (!connectionTest)
            {
                throw new HttpRequestException("Cannot connect to the server. Please check your internet connection.");
            }

            // Use the generic documents endpoint since SimpleFileDocument is a Document type
            // IMPORTANT: Cast to Document to force polymorphic serialization with $type discriminator
            var json = JsonSerializer.Serialize<Document>(fileDocument, _jsonOptions);
            Debug.WriteLine($"[Frontend] Serialized JSON (before sending): {json}");
            
            // Use StringContent instead of PostAsJsonAsync to ensure our custom JsonSerializerOptions are used
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("api/documents", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var createdDocument = JsonSerializer.Deserialize<SimpleFileDocument>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] File document created successfully with ID: {createdDocument?.Id}");
                return createdDocument?.Id;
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
            // iOS may cancel requests (error -999) when navigating away - don't crash
            Debug.WriteLine($"[Frontend] Request was cancelled in AddSimpleFileDocumentAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in AddSimpleFileDocumentAsync: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddSimpleFileDocumentAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<List<SimpleFileDocument>?> GetUserFileDocumentsAsync(Guid userId)
    {
        try
        {
            await EnsureAuthenticatedAsync();
            
            // Get all user documents and filter for SimpleFileDocument type
            var response = await _client.GetAsync($"api/documents/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                // Note: The backend returns all document types
                // We need to filter for SimpleFileDocument on the client side
                // For now, we'll parse as a generic list and filter
                var allDocuments = JsonSerializer.Deserialize<List<Document>>(responseContent, _jsonOptions);
                var fileDocuments = allDocuments?
                    .OfType<SimpleFileDocument>()
                    .ToList() ?? new List<SimpleFileDocument>();
                
                Debug.WriteLine($"[Frontend] Successfully retrieved {fileDocuments.Count} file documents");
                return fileDocuments;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return new List<SimpleFileDocument>();
            }
            else
            {
                return new List<SimpleFileDocument>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserFileDocumentsAsync: {ex.Message}");
            return new List<SimpleFileDocument>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserFileDocumentsAsync: {ex.Message}");
            return new List<SimpleFileDocument>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserFileDocumentsAsync: {ex.Message}");
            return new List<SimpleFileDocument>();
        }
    }

    public async Task<bool> UpdateSimpleFileDocumentAsync(SimpleFileDocument fileDocument)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to update file document:");
            Debug.WriteLine($"[Frontend] ID: {fileDocument.Id}");
            Debug.WriteLine($"[Frontend] Title: {fileDocument.Title}");
            Debug.WriteLine($"[Frontend] OwnerId: {fileDocument.OwnerId}");
            Debug.WriteLine($"[Frontend] Elements count: {fileDocument.Elements?.Count ?? 0}");

            await EnsureAuthenticatedAsync();

            // IMPORTANT: Cast to Document to force polymorphic serialization with $type discriminator
            var json = JsonSerializer.Serialize<Document>(fileDocument, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            // Use StringContent instead of PutAsJsonAsync to ensure our custom JsonSerializerOptions are used
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PutAsync($"api/documents/{fileDocument.Id}", content);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] File document updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating file document: {response.StatusCode}");
                Debug.WriteLine($"[Frontend] Error details: {responseContent}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            // iOS may cancel requests (error -999) when navigating away - don't crash
            Debug.WriteLine($"[Frontend] Request was cancelled in UpdateSimpleFileDocumentAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in UpdateSimpleFileDocumentAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateSimpleFileDocumentAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteSimpleFileDocumentAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting file document with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/documents/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] File document deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting file document: {response.StatusCode}");
                Debug.WriteLine($"[Frontend] Error details: {responseContent}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            // iOS may cancel requests (error -999) when navigating away - don't crash
            Debug.WriteLine($"[Frontend] Request was cancelled in DeleteSimpleFileDocumentAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in DeleteSimpleFileDocumentAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteSimpleFileDocumentAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}
