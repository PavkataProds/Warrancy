using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication.Services;

/// <summary>
/// API client for template operations
/// </summary>
public class TemplateApiClient : BaseApiClient
{
    public TemplateApiClient() : base()
    {
    }

    /// <summary>
    /// Get all templates for a specific user
    /// </summary>
    public async Task<List<DocumentTemplate>> GetUserTemplatesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting templates for user: {userId}");
            await EnsureAuthenticatedAsync();
            
            var response = await _client.GetAsync($"api/templates/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var templates = JsonSerializer.Deserialize<List<DocumentTemplate>>(responseContent, _jsonOptions) 
                    ?? new List<DocumentTemplate>();
                
                Debug.WriteLine($"[Frontend] Successfully retrieved {templates.Count} templates");
                return templates;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return new List<DocumentTemplate>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting templates: {response.StatusCode}");
                return new List<DocumentTemplate>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserTemplatesAsync: {ex.Message}");
            return new List<DocumentTemplate>();
        }
    }

    /// <summary>
    /// Get a specific template by ID
    /// </summary>
    public async Task<DocumentTemplate?> GetTemplateByIdAsync(Guid templateId, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting template: {templateId} for user: {userId}");
            await EnsureAuthenticatedAsync();
            
            var response = await _client.GetAsync($"api/templates/{templateId}?userId={userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var template = JsonSerializer.Deserialize<DocumentTemplate>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved template: {template?.Name}");
                return template;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return null;
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Debug.WriteLine($"[Frontend] Template not found: {templateId}");
                return null;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting template: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetTemplateByIdAsync: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Create a new template
    /// </summary>
    public async Task<DocumentTemplate?> CreateTemplateAsync(DocumentTemplate template, Guid userId)
    {
        try
        {
            Debug.WriteLine("[Frontend] Creating new template:");
            Debug.WriteLine($"[Frontend] Name: {template.Name}");
            Debug.WriteLine($"[Frontend] Fields: {template.Fields.Count}");

            await EnsureAuthenticatedAsync();

            var json = JsonSerializer.Serialize(template, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PostAsync($"api/templates?userId={userId}", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var createdTemplate = JsonSerializer.Deserialize<DocumentTemplate>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Template created successfully with ID: {createdTemplate?.Id}");
                return createdTemplate;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                Debug.WriteLine($"[Frontend] Validation error: {responseContent}");
                throw new InvalidOperationException($"Validation error: {responseContent}");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error creating template: {response.StatusCode}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or HttpRequestException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in CreateTemplateAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Update an existing template
    /// </summary>
    public async Task<bool> UpdateTemplateAsync(DocumentTemplate template, Guid userId)
    {
        try
        {
            Debug.WriteLine("[Frontend] Updating template:");
            Debug.WriteLine($"[Frontend] ID: {template.Id}");
            Debug.WriteLine($"[Frontend] Name: {template.Name}");
            Debug.WriteLine($"[Frontend] Fields: {template.Fields.Count}");

            await EnsureAuthenticatedAsync();

            var json = JsonSerializer.Serialize(template, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PutAsync($"api/templates/{template.Id}?userId={userId}", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Template updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
            {
                Debug.WriteLine("[Frontend] Not authorized to update this template");
                throw new UnauthorizedAccessException("You do not have permission to update this template.");
            }
            else if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                Debug.WriteLine($"[Frontend] Validation error: {responseContent}");
                throw new InvalidOperationException($"Validation error: {responseContent}");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating template: {response.StatusCode}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or HttpRequestException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateTemplateAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Delete a template
    /// </summary>
    public async Task<bool> DeleteTemplateAsync(Guid templateId, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting template: {templateId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/templates/{templateId}?userId={userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Template deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
            {
                Debug.WriteLine("[Frontend] Not authorized to delete this template");
                throw new UnauthorizedAccessException("You do not have permission to delete this template.");
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Debug.WriteLine($"[Frontend] Template not found: {templateId}");
                throw new InvalidOperationException("Template not found.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting template: {response.StatusCode}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or HttpRequestException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteTemplateAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Duplicate an existing template
    /// </summary>
    public async Task<DocumentTemplate?> DuplicateTemplateAsync(Guid templateId, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Duplicating template: {templateId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.PostAsync($"api/templates/{templateId}/duplicate?userId={userId}", null);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var duplicatedTemplate = JsonSerializer.Deserialize<DocumentTemplate>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Template duplicated successfully with ID: {duplicatedTemplate?.Id}");
                return duplicatedTemplate;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                Debug.WriteLine($"[Frontend] Template not found: {templateId}");
                throw new InvalidOperationException("Template not found or access denied.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error duplicating template: {response.StatusCode}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or InvalidOperationException or HttpRequestException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DuplicateTemplateAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Get all shared/public templates (future feature)
    /// </summary>
    public async Task<List<DocumentTemplate>> GetSharedTemplatesAsync()
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting shared templates");
            await EnsureAuthenticatedAsync();
            
            var response = await _client.GetAsync($"api/templates/shared");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var templates = JsonSerializer.Deserialize<List<DocumentTemplate>>(responseContent, _jsonOptions) 
                    ?? new List<DocumentTemplate>();
                
                Debug.WriteLine($"[Frontend] Successfully retrieved {templates.Count} shared templates");
                return templates;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting shared templates: {response.StatusCode}");
                return new List<DocumentTemplate>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetSharedTemplatesAsync: {ex.Message}");
            return new List<DocumentTemplate>();
        }
    }
}
