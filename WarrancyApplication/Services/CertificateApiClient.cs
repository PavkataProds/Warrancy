using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Services;

public class CertificateApiClient : BaseApiClient
{
    public CertificateApiClient() : base()
    {
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync("api/certificates/user/00000000-0000-0000-0000-000000000000");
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

    public async Task<Guid?> AddCertificateAsync(Certificate certificate)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to send certificate:");
            Debug.WriteLine($"[Frontend] Title: {certificate.Title}");
            Debug.WriteLine($"[Frontend] CertificateNumber: {certificate.CertificateNumber}");
            Debug.WriteLine($"[Frontend] CertificateType: {certificate.CertificateType}");
            Debug.WriteLine($"[Frontend] IssuingAuthority: {certificate.IssuingAuthority}");

            await EnsureAuthenticatedAsync();

            var connectionTest = await TestConnectionAsync();
            if (!connectionTest)
            {
                throw new HttpRequestException("Cannot connect to the server. Please check your internet connection.");
            }

            var response = await _client.PostAsJsonAsync("api/certificates", certificate, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var createdCertificate = JsonSerializer.Deserialize<Certificate>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Certificate created successfully with ID: {createdCertificate?.Id}");
                return createdCertificate?.Id;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                throw new HttpRequestException($"Server error: {response.StatusCode} - {responseContent}");
            }
        }
        catch (TaskCanceledException ex)
        {
            // iOS may cancel requests (error -999) when navigating away - don't crash
            Debug.WriteLine($"[Frontend] Request was cancelled in AddCertificateAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in AddCertificateAsync: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddCertificateAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<Certificate?> GetCertificateAsync(Guid id)
    {
        try
        {
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync($"api/documents/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode)
                return JsonSerializer.Deserialize<Certificate>(responseContent, _jsonOptions);
            Debug.WriteLine($"[Frontend] Error getting certificate {id}: {response.StatusCode}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetCertificateAsync: {ex.Message}");
            return null;
        }
    }

    public async Task<List<Certificate>?> GetUserCertificatesAsync(Guid userId)
    {
        try
        {
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync($"api/certificates/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var certificates = JsonSerializer.Deserialize<List<Certificate>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {certificates?.Count} certificates");
                return certificates;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                await HandleUnauthorizedAsync();
                return new List<Certificate>();
            }
            else
            {
                return new List<Certificate>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserCertificatesAsync: {ex.Message}");
            return new List<Certificate>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserCertificatesAsync: {ex.Message}");
            return new List<Certificate>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserCertificatesAsync: {ex.Message}");
            return new List<Certificate>();
        }
    }

    public async Task<List<Certificate>?> GetExpiringCertificatesAsync(Guid userId)
    {
        try
        {
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync($"api/certificates/user/{userId}/expiring");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var certificates = JsonSerializer.Deserialize<List<Certificate>>(responseContent, _jsonOptions);
                return certificates;
            }
            else
            {
                return new List<Certificate>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetExpiringCertificatesAsync: {ex.Message}");
            return new List<Certificate>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetExpiringCertificatesAsync: {ex.Message}");
            return new List<Certificate>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetExpiringCertificatesAsync: {ex.Message}");
            return new List<Certificate>();
        }
    }

    public async Task<bool> UpdateCertificateAsync(Certificate certificate)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to update certificate:");
            Debug.WriteLine($"[Frontend] ID: {certificate.Id}");
            Debug.WriteLine($"[Frontend] Title: {certificate.Title}");
            Debug.WriteLine($"[Frontend] OwnerId: {certificate.OwnerId}");
            Debug.WriteLine($"[Frontend] Elements count: {certificate.Elements?.Count ?? 0}");

            await EnsureAuthenticatedAsync();

            // Send the full certificate object including Elements (image data)
            var json = JsonSerializer.Serialize(certificate, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PutAsJsonAsync($"api/certificates/{certificate.Id}", certificate, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Certificate updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating certificate: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in UpdateCertificateAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in UpdateCertificateAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateCertificateAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteCertificateAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting certificate with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/certificates/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Certificate deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting certificate: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in DeleteCertificateAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in DeleteCertificateAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteCertificateAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}