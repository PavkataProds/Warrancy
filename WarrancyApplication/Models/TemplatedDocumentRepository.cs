using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Models;

public static class TemplatedDocumentRepository
{
    private static readonly TemplatedDocumentApiClient _apiClient = new();
    public static ObservableCollection<TemplatedDocument> TemplatedDocuments { get; set; } = new();

    public static async Task<bool> AddTemplatedDocumentAsync(TemplatedDocument document)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add templated document: {document.Title}");
            var id = await _apiClient.AddTemplatedDocumentAsync(document);

            if (id.HasValue)
            {
                Debug.WriteLine($"[Repository] Successfully added templated document with ID: {id}");
                document.Id = id.Value;
                TemplatedDocuments.Add(document);
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add templated document - no ID returned");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding templated document: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> UpdateTemplatedDocumentAsync(TemplatedDocument document)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to update templated document: {document.Title}");
            var success = await _apiClient.UpdateTemplatedDocumentAsync(document);

            if (success)
            {
                var existing = TemplatedDocuments.FirstOrDefault(d => d.Id == document.Id);
                if (existing != null)
                {
                    var index = TemplatedDocuments.IndexOf(existing);
                    TemplatedDocuments[index] = document;
                }
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception updating templated document: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> DeleteTemplatedDocumentAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to delete templated document: {id}");
            var success = await _apiClient.DeleteTemplatedDocumentAsync(id);

            if (success)
            {
                var document = TemplatedDocuments.FirstOrDefault(d => d.Id == id);
                if (document != null)
                {
                    TemplatedDocuments.Remove(document);
                }
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception deleting templated document: {ex.Message}");
            return false;
        }
    }

    public static async Task LoadUserTemplatedDocumentsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading templated documents for user: {userId}");
            var documents = await _apiClient.GetUserTemplatedDocumentsAsync(userId);

            if (documents != null)
            {
                TemplatedDocuments.Clear();
                foreach (var document in documents)
                {
                    TemplatedDocuments.Add(document);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {documents.Count} templated documents");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading templated documents: {ex.Message}");
        }
    }
}
