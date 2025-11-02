using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication;

public static class WarrantyRepository
{
    private static readonly WarrantyApiClient _apiClient = new();
    public static ObservableCollection<Warranty> Warranties { get; set; } = new();

    public static async Task<bool> AddWarrantyAsync(Warranty warranty)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add warranty: {warranty.Title}");
            var id = await _apiClient.AddWarrantyAsync(warranty);
            
            if (id.HasValue)
            {
                Debug.WriteLine($"[Repository] Successfully added warranty with ID: {id}");
                warranty.Id = id.Value;
                Warranties.Add(warranty);
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add warranty - no ID returned");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding warranty: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> UpdateWarrantyAsync(Warranty warranty)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to update warranty: {warranty.Title}");
            var success = await _apiClient.UpdateWarrantyAsync(warranty);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully updated warranty with ID: {warranty.Id}");
                
                // Update the warranty in the collection
                var existingWarranty = Warranties.FirstOrDefault(w => w.Id == warranty.Id);
                if (existingWarranty != null)
                {
                    var index = Warranties.IndexOf(existingWarranty);
                    Warranties[index] = warranty;
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to update warranty");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception updating warranty: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> DeleteWarrantyAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to delete warranty with ID: {id}");
            var success = await _apiClient.DeleteWarrantyAsync(id);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully deleted warranty with ID: {id}");
                
                // Remove the warranty from the collection
                var warranty = Warranties.FirstOrDefault(w => w.Id == id);
                if (warranty != null)
                {
                    Warranties.Remove(warranty);
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to delete warranty");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception deleting warranty: {ex.Message}");
            return false;
        }
    }

    public static async Task<Warranty?> GetWarrantyAsync(Guid id)
    {
        return await _apiClient.GetWarrantyAsync(id);
    }

    public static async Task LoadUserWarrantiesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading warranties for user: {userId}");
            var warranties = await _apiClient.GetUserWarrantiesAsync(userId);
            
            if (warranties != null)
            {
                Warranties.Clear();
                foreach (var warranty in warranties)
                {
                    Warranties.Add(warranty);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {warranties.Count} warranties");
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to load warranties");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading warranties: {ex.Message}");
        }
    }

    public static async Task<List<Warranty>?> GetExpiringWarrantiesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading expiring warranties for user: {userId}");
            var warranties = await _apiClient.GetExpiringWarrantiesAsync(userId);
            
            if (warranties != null)
            {
                Debug.WriteLine($"[Repository] Successfully loaded {warranties.Count} expiring warranties");
                return warranties;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to load expiring warranties");
                return new List<Warranty>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading expiring warranties: {ex.Message}");
            return new List<Warranty>();
        }
    }
}
