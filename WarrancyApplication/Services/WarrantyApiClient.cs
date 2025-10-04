using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using WarrancyApplication.Models;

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
        PropertyNameCaseInsensitive = true
    };

    public WarrantyApiClient()
    {
#if DEBUG
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true // Only for development
        };
        _client = new HttpClient(handler);
#else
        _client = new HttpClient();
#endif
        _client.BaseAddress = new Uri(_baseUrl);
        _client.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        
        Debug.WriteLine($"[Frontend] WarrantyApiClient initialized with base URL: {_baseUrl}");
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

            var json = JsonSerializer.Serialize(warranty);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PostAsJsonAsync("api/documents/warranty", warranty);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var createdWarranty = JsonSerializer.Deserialize<Warranty>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Warranty created successfully with ID: {createdWarranty?.Id}");
                return createdWarranty?.Id;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error creating warranty: {response.StatusCode}");
                Debug.WriteLine($"[Frontend] Error details: {responseContent}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddWarrantyAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            if (ex is HttpRequestException httpEx)
            {
                Debug.WriteLine($"[Frontend] HTTP error details: {httpEx.Message}");
            }
            return null;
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

            var response = await _client.GetAsync($"api/documents/user/{userId}/warranties");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var warranties = JsonSerializer.Deserialize<List<Warranty>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {warranties?.Count} warranties");
                return warranties;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting warranties: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserWarrantiesAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return null;
        }
    }
}