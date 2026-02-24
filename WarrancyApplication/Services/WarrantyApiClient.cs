using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;
using WarrancyApplication.Services;

namespace WarrancyApplication;

public class WarrantyApiClient : BaseApiClient
{
    public WarrantyApiClient() : base()
    {
    }

    // Test connection method
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Testing connection to backend...");
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync("api/warranties/user/00000000-0000-0000-0000-000000000000");
            Debug.WriteLine($"[Frontend] Connection test response: {response.StatusCode}");
            return response.StatusCode != System.Net.HttpStatusCode.NotFound; // Any response means connection works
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

    public async Task<Guid?> AddWarrantyAsync(Warranty warranty)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to send warranty:");
            Debug.WriteLine($"[Frontend] Title: {warranty.Title}");
            Debug.WriteLine($"[Frontend] ProductName: {warranty.ProductName}");
            Debug.WriteLine($"[Frontend] SerialNumber: {warranty.SerialNumber}");
            Debug.WriteLine($"[Frontend] OwnerId: {warranty.OwnerId}");
            Debug.WriteLine($"[Frontend] ExpirationDate: {warranty.ExpirationDate}");

            // Ensure authentication
            await EnsureAuthenticatedAsync();

            // Test connection first
            var connectionTest = await TestConnectionAsync();
            if (!connectionTest)
            {
                Debug.WriteLine("[Frontend] Connection test failed before adding warranty");
                throw new HttpRequestException("Cannot connect to the server. Please check your internet connection.");
            }

            var json = JsonSerializer.Serialize(warranty, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PostAsJsonAsync("api/warranties", warranty, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var createdWarranty = JsonSerializer.Deserialize<Warranty>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Warranty created successfully with ID: {createdWarranty?.Id}");
                return createdWarranty?.Id;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error creating warranty: {response.StatusCode}");
                Debug.WriteLine($"[Frontend] Error details: {responseContent}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            Debug.WriteLine("[Frontend] Request timed out");
            throw new TimeoutException("Request timed out. Please check your internet connection.");
        }
        catch (TaskCanceledException ex)
        {
            // Request was cancelled (e.g., user navigated away) - don't crash, just return gracefully
            Debug.WriteLine($"[Frontend] Request cancelled in AddWarrantyAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            // Operation was cancelled - don't crash, just return gracefully
            Debug.WriteLine($"[Frontend] Operation cancelled in AddWarrantyAsync: {ex.Message}");
            return null;
        }
        catch (HttpRequestException)
        {
            throw; // Re-throw HTTP exceptions as-is
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddWarrantyAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<Warranty?> GetWarrantyAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting warranty with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/documents/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var warranty = JsonSerializer.Deserialize<Warranty>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved warranty: {warranty?.Title}");
                return warranty;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return null;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting warranty: {response.StatusCode}");
                return null;
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetWarrantyAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetWarrantyAsync: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetWarrantyAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return null;
        }
    }

    public async Task<List<Warranty>?> GetUserWarrantiesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting warranties for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/warranties/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var warranties = JsonSerializer.Deserialize<List<Warranty>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {warranties?.Count} warranties");
                return warranties;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return new List<Warranty>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting warranties: {response.StatusCode}");
                return new List<Warranty>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserWarrantiesAsync: {ex.Message}");
            return new List<Warranty>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserWarrantiesAsync: {ex.Message}");
            return new List<Warranty>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserWarrantiesAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Warranty>();
        }
    }

    public async Task<List<Warranty>?> GetExpiringWarrantiesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting expiring warranties for user: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/warranties/user/{userId}/expiring");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var warranties = JsonSerializer.Deserialize<List<Warranty>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {warranties?.Count} expiring warranties");
                return warranties;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return new List<Warranty>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting expiring warranties: {response.StatusCode}");
                return new List<Warranty>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetExpiringWarrantiesAsync: {ex.Message}");
            return new List<Warranty>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetExpiringWarrantiesAsync: {ex.Message}");
            return new List<Warranty>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetExpiringWarrantiesAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Warranty>();
        }
    }

    public async Task<bool> UpdateWarrantyAsync(Warranty warranty)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to update warranty:");
            Debug.WriteLine($"[Frontend] ID: {warranty.Id}");
            Debug.WriteLine($"[Frontend] Title: {warranty.Title}");
            Debug.WriteLine($"[Frontend] ProductName: {warranty.ProductName}");
            Debug.WriteLine($"[Frontend] OwnerId: {warranty.OwnerId}");
            Debug.WriteLine($"[Frontend] Elements count: {warranty.Elements?.Count ?? 0}");

            await EnsureAuthenticatedAsync();

            // Send the full warranty object including Elements (image data)
            var json = JsonSerializer.Serialize(warranty, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PutAsJsonAsync($"api/warranties/{warranty.Id}", warranty, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Warranty updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating warranty: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in UpdateWarrantyAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in UpdateWarrantyAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateWarrantyAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteWarrantyAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting warranty with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/warranties/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Warranty deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting warranty: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in DeleteWarrantyAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in DeleteWarrantyAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteWarrantyAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}