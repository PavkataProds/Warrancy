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
        catch (TaskCanceledException ex)
        {
            // iOS may cancel requests (error -999) when navigating away - don't crash
            Debug.WriteLine($"[Frontend] Request was cancelled in AddInvoiceAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in AddInvoiceAsync: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddInvoiceAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<Invoice?> GetInvoiceAsync(Guid id)
    {
        try
        {
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync($"api/invoices/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode)
                return JsonSerializer.Deserialize<Invoice>(responseContent, _jsonOptions);
            Debug.WriteLine($"[Frontend] Error getting invoice {id}: {response.StatusCode}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetInvoiceAsync: {ex.Message}");
            return null;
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
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return new List<Invoice>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting invoices: {response.StatusCode}");
                return new List<Invoice>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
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
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetOverdueInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetOverdueInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetOverdueInvoicesAsync: {ex.Message}");
            return new List<Invoice>();
        }
    }

    public async Task<bool> UpdateInvoiceAsync(Invoice invoice)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to update invoice:");
            Debug.WriteLine($"[Frontend] ID: {invoice.Id}");
            Debug.WriteLine($"[Frontend] Title: {invoice.Title}");
            Debug.WriteLine($"[Frontend] OwnerId: {invoice.OwnerId}");
            Debug.WriteLine($"[Frontend] Elements count: {invoice.Elements?.Count ?? 0}");

            await EnsureAuthenticatedAsync();

            // Send the full invoice object including Elements (image data)
            var json = JsonSerializer.Serialize(invoice, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PutAsJsonAsync($"api/invoices/{invoice.Id}", invoice, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Invoice updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating invoice: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in UpdateInvoiceAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in UpdateInvoiceAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateInvoiceAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteInvoiceAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting invoice with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/invoices/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Invoice deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting invoice: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in DeleteInvoiceAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in DeleteInvoiceAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteInvoiceAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}