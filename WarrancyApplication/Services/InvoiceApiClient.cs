using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Services;

public class InvoiceApiClient : BaseApiClient
{
    public InvoiceApiClient() : base()
    {
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Testing connection to backend...");
            await EnsureAuthenticatedAsync();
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

            await EnsureAuthenticatedAsync();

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
            await EnsureAuthenticatedAsync();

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
            await EnsureAuthenticatedAsync();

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