using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Models;

public static class InvoiceRepository
{
    private static readonly InvoiceApiClient _apiClient = new();
    public static ObservableCollection<Invoice> Invoices { get; set; } = new();

    public static async Task<bool> AddInvoiceAsync(Invoice invoice)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add invoice: {invoice.Title}");
            var id = await _apiClient.AddInvoiceAsync(invoice);
            
            if (id.HasValue)
            {
                Debug.WriteLine($"[Repository] Successfully added invoice with ID: {id}");
                invoice.Id = id.Value;
                Invoices.Add(invoice);
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add invoice - no ID returned");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding invoice: {ex.Message}");
            return false;
        }
    }

    public static async Task LoadUserInvoicesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading invoices for user: {userId}");
            var invoices = await _apiClient.GetUserInvoicesAsync(userId);
            
            if (invoices != null)
            {
                Invoices.Clear();
                foreach (var invoice in invoices)
                {
                    Invoices.Add(invoice);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {invoices.Count} invoices");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading invoices: {ex.Message}");
        }
    }

    public static async Task<List<Invoice>?> GetOverdueInvoicesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading overdue invoices for user: {userId}");
            var invoices = await _apiClient.GetOverdueInvoicesAsync(userId);
            
            if (invoices != null)
            {
                Debug.WriteLine($"[Repository] Successfully loaded {invoices.Count} overdue invoices");
                return invoices;
            }
            else
            {
                return new List<Invoice>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading overdue invoices: {ex.Message}");
            return new List<Invoice>();
        }
    }
}