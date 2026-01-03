using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Models;

public static class SimpleFileDocumentRepository
{
    private static readonly SimpleFileDocumentApiClient _apiClient = new();
    public static ObservableCollection<SimpleFileDocument> FileDocuments { get; set; } = new();

    public static async Task<bool> AddSimpleFileDocumentAsync(SimpleFileDocument fileDocument)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add file document: {fileDocument.Title}");
            var id = await _apiClient.AddSimpleFileDocumentAsync(fileDocument);
            
            if (id.HasValue)
            {
                Debug.WriteLine($"[Repository] Successfully added file document with ID: {id}");
                fileDocument.Id = id.Value;
                FileDocuments.Add(fileDocument);
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add file document - no ID returned");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding file document: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> UpdateSimpleFileDocumentAsync(SimpleFileDocument fileDocument)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to update file document: {fileDocument.Title}");
            var success = await _apiClient.UpdateSimpleFileDocumentAsync(fileDocument);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully updated file document with ID: {fileDocument.Id}");
                
                var existingDocument = FileDocuments.FirstOrDefault(d => d.Id == fileDocument.Id);
                if (existingDocument != null)
                {
                    var index = FileDocuments.IndexOf(existingDocument);
                    FileDocuments[index] = fileDocument;
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to update file document");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception updating file document: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> DeleteSimpleFileDocumentAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to delete file document with ID: {id}");
            var success = await _apiClient.DeleteSimpleFileDocumentAsync(id);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully deleted file document with ID: {id}");
                
                var document = FileDocuments.FirstOrDefault(d => d.Id == id);
                if (document != null)
                {
                    FileDocuments.Remove(document);
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to delete file document");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception deleting file document: {ex.Message}");
            return false;
        }
    }

    public static async Task LoadUserFileDocumentsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading file documents for user: {userId}");
            var documents = await _apiClient.GetUserFileDocumentsAsync(userId);
            
            if (documents != null)
            {
                FileDocuments.Clear();
                foreach (var document in documents)
                {
                    FileDocuments.Add(document);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {documents.Count} file documents");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading file documents: {ex.Message}");
        }
    }
}
