using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net; // Add this for HttpStatusCode
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication;

public class WarrantyApiClient
{
    private readonly HttpClient _client;
#if DEBUG
    private readonly string _baseUrl = "https://10.0.2.2:7292"; // Android Emulator special IP for local development
#else
    private readonly string _baseUrl = "https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net"; // Azure production URL
#endif
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public WarrantyApiClient()
    {
        var handler = new HttpClientHandler();
        
#if DEBUG
        // For development - ignore SSL certificate errors for local testing
        handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
#else
        // For production - use default validation (Azure certificates should be valid)
        // handler.ServerCertificateCustomValidationCallback is not set, so it uses default validation
#endif
        
        _client = new HttpClient(handler);
        _client.BaseAddress = new Uri(_baseUrl);
        _client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        _client.Timeout = TimeSpan.FromSeconds(30); // Add timeout
        
        Debug.WriteLine($"[Frontend] WarrantyApiClient initialized with base URL: {_baseUrl}");
    }

    // Test connection method
    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Testing connection to backend...");
            var response = await _client.GetAsync("api/warranties/user/00000000-0000-0000-0000-000000000000");
            Debug.WriteLine($"[Frontend] Connection test response: {response.StatusCode}");
            return response.StatusCode != HttpStatusCode.NotFound; // Any response means connection works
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
                return new List<Warranty>(); // Return empty list instead of null
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting warranties: {response.StatusCode}");
                return new List<Warranty>(); // Return empty list instead of null
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserWarrantiesAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Warranty>(); // Return empty list instead of null
        }
    }

    // Add method to get expiring warranties from the new controller
    public async Task<List<Warranty>?> GetExpiringWarrantiesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting expiring warranties for user: {userId}");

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
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetExpiringWarrantiesAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Warranty>();
        }
    }
}