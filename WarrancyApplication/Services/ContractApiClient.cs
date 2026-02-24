using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Models.Element;

namespace WarrancyApplication.Services;

public class ContractApiClient : BaseApiClient
{
    public ContractApiClient() : base()
    {
    }

    public async Task<bool> TestConnectionAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Testing connection to backend...");
            await EnsureAuthenticatedAsync();
            var response = await _client.GetAsync("api/contracts/user/00000000-0000-0000-0000-000000000000");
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

            await EnsureAuthenticatedAsync();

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
        catch (TaskCanceledException ex)
        {
            // Request was cancelled (e.g., user navigated away) - don't crash, just return gracefully
            Debug.WriteLine($"[Frontend] Request cancelled in AddContractAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            // Operation was cancelled - don't crash, just return gracefully
            Debug.WriteLine($"[Frontend] Operation cancelled in AddContractAsync: {ex.Message}");
            return null;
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
            await EnsureAuthenticatedAsync();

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
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetContractAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetContractAsync: {ex.Message}");
            return null;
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
            await EnsureAuthenticatedAsync();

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
                await HandleUnauthorizedAsync();
                return new List<Contract>();
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting contracts: {response.StatusCode}");
                return new List<Contract>();
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetUserContractsAsync: {ex.Message}");
            return new List<Contract>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetUserContractsAsync: {ex.Message}");
            return new List<Contract>();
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
            await EnsureAuthenticatedAsync();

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
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetExpiringContractsAsync: {ex.Message}");
            return new List<Contract>();
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetExpiringContractsAsync: {ex.Message}");
            return new List<Contract>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetExpiringContractsAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return new List<Contract>();
        }
    }

    public async Task<bool> UpdateContractAsync(Contract contract)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to update contract:");
            Debug.WriteLine($"[Frontend] ID: {contract.Id}");
            Debug.WriteLine($"[Frontend] Title: {contract.Title}");
            Debug.WriteLine($"[Frontend] OwnerId: {contract.OwnerId}");
            Debug.WriteLine($"[Frontend] Elements count: {contract.Elements?.Count ?? 0}");

            await EnsureAuthenticatedAsync();

            // Send the full contract object including Elements (image data)
            var json = JsonSerializer.Serialize(contract, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON: {json}");

            var response = await _client.PutAsJsonAsync($"api/contracts/{contract.Id}", contract, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Contract updated successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating contract: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in UpdateContractAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in UpdateContractAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateContractAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteContractAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting contract with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/contracts/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] Contract deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting contract: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in DeleteContractAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in DeleteContractAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteContractAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }
}