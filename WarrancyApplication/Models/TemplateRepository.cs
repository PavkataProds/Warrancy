using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Models;

/// <summary>
/// Repository for managing document templates with local caching
/// </summary>
public static class TemplateRepository
{
    private static readonly TemplateApiClient _apiClient = new();
    
    /// <summary>
    /// Observable collection of user's templates for UI binding
    /// </summary>
    public static ObservableCollection<DocumentTemplate> Templates { get; set; } = new();

    /// <summary>
    /// Add a new template
    /// </summary>
    public static async Task<DocumentTemplate?> AddTemplateAsync(DocumentTemplate template, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add template: {template.Name}");
            var createdTemplate = await _apiClient.CreateTemplateAsync(template, userId);
            
            if (createdTemplate != null)
            {
                Debug.WriteLine($"[Repository] Successfully added template with ID: {createdTemplate.Id}");
                Templates.Add(createdTemplate);
                return createdTemplate;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add template - no template returned");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding template: {ex.Message}");
            throw; // Propagate exception to UI for error handling
        }
    }

    /// <summary>
    /// Update an existing template
    /// </summary>
    public static async Task<bool> UpdateTemplateAsync(DocumentTemplate template, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to update template: {template.Name}");
            var success = await _apiClient.UpdateTemplateAsync(template, userId);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully updated template with ID: {template.Id}");
                
                // Update the template in the collection
                var existingTemplate = Templates.FirstOrDefault(t => t.Id == template.Id);
                if (existingTemplate != null)
                {
                    var index = Templates.IndexOf(existingTemplate);
                    Templates[index] = template;
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to update template");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception updating template: {ex.Message}");
            throw; // Propagate exception to UI for error handling
        }
    }

    /// <summary>
    /// Delete a template
    /// </summary>
    public static async Task<bool> DeleteTemplateAsync(Guid templateId, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to delete template with ID: {templateId}");
            var success = await _apiClient.DeleteTemplateAsync(templateId, userId);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully deleted template with ID: {templateId}");
                
                // Remove the template from the collection
                var template = Templates.FirstOrDefault(t => t.Id == templateId);
                if (template != null)
                {
                    Templates.Remove(template);
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to delete template");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception deleting template: {ex.Message}");
            throw; // Propagate exception to UI for error handling
        }
    }

    /// <summary>
    /// Get a specific template by ID
    /// </summary>
    public static async Task<DocumentTemplate?> GetTemplateAsync(Guid templateId, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Getting template: {templateId}");
            
            // First check local cache
            var cachedTemplate = Templates.FirstOrDefault(t => t.Id == templateId);
            if (cachedTemplate != null)
            {
                Debug.WriteLine($"[Repository] Template found in cache: {cachedTemplate.Name}");
                return cachedTemplate;
            }
            
            // If not in cache, fetch from API
            var template = await _apiClient.GetTemplateByIdAsync(templateId, userId);
            if (template != null)
            {
                Debug.WriteLine($"[Repository] Template fetched from API: {template.Name}");
            }
            return template;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception getting template: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Duplicate an existing template
    /// </summary>
    public static async Task<DocumentTemplate?> DuplicateTemplateAsync(Guid templateId, Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to duplicate template: {templateId}");
            var duplicatedTemplate = await _apiClient.DuplicateTemplateAsync(templateId, userId);
            
            if (duplicatedTemplate != null)
            {
                Debug.WriteLine($"[Repository] Successfully duplicated template with new ID: {duplicatedTemplate.Id}");
                Templates.Add(duplicatedTemplate);
                return duplicatedTemplate;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to duplicate template");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception duplicating template: {ex.Message}");
            throw; // Propagate exception to UI for error handling
        }
    }

    /// <summary>
    /// Load all templates for a user
    /// </summary>
    public static async Task LoadUserTemplatesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading templates for user: {userId}");
            var templates = await _apiClient.GetUserTemplatesAsync(userId);
            
            if (templates != null)
            {
                Templates.Clear();
                foreach (var template in templates)
                {
                    Templates.Add(template);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {templates.Count} templates");
            }
            else
            {
                Debug.WriteLine("[Repository] No templates loaded");
                Templates.Clear();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading templates: {ex.Message}");
            Templates.Clear();
        }
    }

    /// <summary>
    /// Get all shared/public templates (future feature)
    /// </summary>
    public static async Task<List<DocumentTemplate>> GetSharedTemplatesAsync()
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading shared templates");
            var templates = await _apiClient.GetSharedTemplatesAsync();
            
            if (templates != null)
            {
                Debug.WriteLine($"[Repository] Successfully loaded {templates.Count} shared templates");
                return templates;
            }
            else
            {
                Debug.WriteLine("[Repository] No shared templates found");
                return new List<DocumentTemplate>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading shared templates: {ex.Message}");
            return new List<DocumentTemplate>();
        }
    }
}
