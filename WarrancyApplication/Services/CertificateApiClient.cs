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
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddCertificateAsync: {ex.Message}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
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
            else
            {
                return new List<Certificate>();
            }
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

            await EnsureAuthenticatedAsync();

            // Create a clean DTO for the update
            var updateDto = new
            {
                id = certificate.Id,
                ownerId = certificate.OwnerId,
                title = certificate.Title,
                certificateNumber = certificate.CertificateNumber,
                issueDate = certificate.IssueDate,
                expirationDate = certificate.ExpirationDate,
                issuingAuthority = certificate.IssuingAuthority,
                certificateType = certificate.CertificateType,
                holderName = certificate.HolderName,
                status = certificate.Status,
                scope = certificate.Scope,
                standardReference = certificate.StandardReference,
                description = certificate.Description
            };

            var json = JsonSerializer.Serialize(updateDto, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PutAsJsonAsync($"api/certificates/{certificate.Id}", updateDto, _jsonOptions);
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
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteCertificateAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}