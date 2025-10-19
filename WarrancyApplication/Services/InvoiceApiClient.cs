using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Services;

public class InvoiceApiClient
{
    private readonly HttpClient _client;
#if DEBUG
    private readonly string _baseUrl = "https://10.0.2.2:7292";
#else
    private readonly string _baseUrl = "https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net";
#endif
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public InvoiceApiClient()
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
        _client.Timeout = TimeSpan.FromSeconds(30);
        
        Debug.WriteLine($"[Frontend] InvoiceApiClient initialized with base URL: {_baseUrl}");
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Testing connection to backend...");
            var response = await _client.GetAsync("api/invoices/user/00000000-0000-0000-0000-000000000000");
            Debug.WriteLine($"[Frontend] Connection test response: {response.StatusCode}");
            return response.StatusCode != HttpStatusCode.NotFound;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Connection test failed: {ex.Message}");
            return false;
        }
    }

    public async Task<Guid?> AddInvoiceAsync(Invoice invoice)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to send invoice:");
            Debug.WriteLine($"[Frontend] Title: {invoice.Title}");
            Debug.WriteLine($"[Frontend] InvoiceNumber: {invoice.InvoiceNumber}");
            Debug.WriteLine($"[Frontend] SupplierName: {invoice.SupplierName}");
            Debug.WriteLine($"[Frontend] CustomerName: {invoice.CustomerName}");
            Debug.WriteLine($"[Frontend] TotalAmount: {invoice.TotalAmount}");

            var connectionTest = await TestConnectionAsync();
            if (!connectionTest)
            {
                Debug.WriteLine("[Frontend] Connection test failed before adding invoice");
                throw new HttpRequestException("Cannot connect to the server. Please check your internet connection.");
            }

            var response = await _client.PostAsJsonAsync("api/invoices", invoice, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var createdInvoice = JsonSerializer.Deserialize<Invoice>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Invoice created successfully with ID: {createdInvoice?.Id}");
                return createdInvoice?.Id;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error creating invoice: {response.StatusCode}");
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddInvoiceAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<List<Invoice>?> GetUserInvoicesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting invoices for user: {userId}");

            var response = await _client.GetAsync($"api/invoices/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var invoices = JsonSerializer.Deserialize<List<Invoice>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {invoices?.Count} invoices");
                return invoices;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting invoices: {response.StatusCode}");
                return new List<Invoice>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
        }
    }

    public async Task<List<Invoice>?> GetOverdueInvoicesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting overdue invoices for user: {userId}");

            var response = await _client.GetAsync($"api/invoices/user/{userId}/overdue");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var invoices = JsonSerializer.Deserialize<List<Invoice>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {invoices?.Count} overdue invoices");
                return invoices;
            }
            else
            {
                return new List<Invoice>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetOverdueInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
        }
    }
}