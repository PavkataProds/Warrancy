using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Services;

public class CertificateApiClient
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

    public CertificateApiClient()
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
        
        Debug.WriteLine($"[Frontend] CertificateApiClient initialized with base URL: {_baseUrl}");
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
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
}