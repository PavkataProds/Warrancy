using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Models;

public static class ContractRepository
{
    private static readonly ContractApiClient _apiClient = new();
    public static ObservableCollection<Contract> Contracts { get; set; } = new();

    public static async Task<bool> AddContractAsync(Contract contract)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add contract: {contract.Title}");
            var id = await _apiClient.AddContractAsync(contract);
            
            if (id.HasValue)
            {
                Debug.WriteLine($"[Repository] Successfully added contract with ID: {id}");
                contract.Id = id.Value;
                Contracts.Add(contract);
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add contract - no ID returned");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding contract: {ex.Message}");
            return false;
        }
    }

    public static async Task<Contract?> GetContractAsync(Guid id)
    {
        return await _apiClient.GetContractAsync(id);
    }

    public static async Task LoadUserContractsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading contracts for user: {userId}");
            var contracts = await _apiClient.GetUserContractsAsync(userId);
            
            if (contracts != null)
            {
                Contracts.Clear();
                foreach (var contract in contracts)
                {
                    Contracts.Add(contract);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {contracts.Count} contracts");
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to load contracts");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading contracts: {ex.Message}");
        }
    }

    public static async Task<List<Contract>?> GetExpiringContractsAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading expiring contracts for user: {userId}");
            var contracts = await _apiClient.GetExpiringContractsAsync(userId);
            
            if (contracts != null)
            {
                Debug.WriteLine($"[Repository] Successfully loaded {contracts.Count} expiring contracts");
                return contracts;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to load expiring contracts");
                return new List<Contract>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading expiring contracts: {ex.Message}");
            return new List<Contract>();
        }
    }
}