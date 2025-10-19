using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Services;

public class ContractApiClient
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

    public ContractApiClient()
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
        
        Debug.WriteLine($"[Frontend] ContractApiClient initialized with base URL: {_baseUrl}");
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Testing connection to backend...");
            var response = await _client.GetAsync("api/contracts/user/00000000-0000-0000-0000-000000000000");
            Debug.WriteLine($"[Frontend] Connection test response: {response.StatusCode}");
            return response.StatusCode != HttpStatusCode.NotFound;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Connection test failed: {ex.Message}");
            return false;
        }
    }

    public async Task<Guid?> AddContractAsync(Contract contract)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to send contract:");
            Debug.WriteLine($"[Frontend] Title: {contract.Title}");
            Debug.WriteLine($"[Frontend] ContractNumber: {contract.ContractNumber}");
            Debug.WriteLine($"[Frontend] ContractType: {contract.ContractType}");
            Debug.WriteLine($"[Frontend] OwnerId: {contract.OwnerId}");
            Debug.WriteLine($"[Frontend] StartDate: {contract.StartDate}");
            Debug.WriteLine($"[Frontend] EndDate: {contract.EndDate}");

            var connectionTest = await TestConnectionAsync();
            if (!connectionTest)
            {
                Debug.WriteLine("[Frontend] Connection test failed before adding contract");
                throw new HttpRequestException("Cannot connect to the server. Please check your internet connection.");
            }

            var json = JsonSerializer.Serialize(contract, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PostAsJsonAsync("api/contracts", contract, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var createdContract = JsonSerializer.Deserialize<Contract>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Contract created successfully with ID: {createdContract?.Id}");
                return createdContract?.Id;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error creating contract: {response.StatusCode}");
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
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in AddContractAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<Contract?> GetContractAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting contract with ID: {id}");

            var response = await _client.GetAsync($"api/documents/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var contract = JsonSerializer.Deserialize<Contract>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved contract: {contract?.Title}");
                return contract;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return null;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting contract: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetContractAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return null;
        }
    }

    public async Task<List<Contract>?> GetUserContractsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting contracts for user: {userId}");

            var response = await _client.GetAsync($"api/contracts/user/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var contracts = JsonSerializer.Deserialize<List<Contract>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {contracts?.Count} contracts");
                return contracts;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return new List<Contract>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting contracts: {response.StatusCode}");
                return new List<Contract>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserContractsAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Contract>();
        }
    }

    public async Task<List<Contract>?> GetExpiringContractsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting expiring contracts for user: {userId}");

            var response = await _client.GetAsync($"api/contracts/user/{userId}/expiring");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var contracts = JsonSerializer.Deserialize<List<Contract>>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved {contracts?.Count} expiring contracts");
                return contracts;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return new List<Contract>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting expiring contracts: {response.StatusCode}");
                return new List<Contract>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetExpiringContractsAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Contract>();
        }
    }
}