using System.Collections.ObjectModel;
using System.Diagnostics;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Models;

public static class CertificateRepository
{
    private static readonly CertificateApiClient _apiClient = new();
    public static ObservableCollection<Certificate> Certificates { get; set; } = new();

    public static async Task<bool> AddCertificateAsync(Certificate certificate)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to add certificate: {certificate.Title}");
            var id = await _apiClient.AddCertificateAsync(certificate);
            
            if (id.HasValue)
            {
                Debug.WriteLine($"[Repository] Successfully added certificate with ID: {id}");
                certificate.Id = id.Value;
                Certificates.Add(certificate);
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to add certificate - no ID returned");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception adding certificate: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> UpdateCertificateAsync(Certificate certificate)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to update certificate: {certificate.Title}");
            var success = await _apiClient.UpdateCertificateAsync(certificate);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully updated certificate with ID: {certificate.Id}");
                
                // Update the certificate in the collection
                var existingCertificate = Certificates.FirstOrDefault(c => c.Id == certificate.Id);
                if (existingCertificate != null)
                {
                    var index = Certificates.IndexOf(existingCertificate);
                    Certificates[index] = certificate;
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to update certificate");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception updating certificate: {ex.Message}");
            return false;
        }
    }

    public static async Task<bool> DeleteCertificateAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Repository] Attempting to delete certificate with ID: {id}");
            var success = await _apiClient.DeleteCertificateAsync(id);
            
            if (success)
            {
                Debug.WriteLine($"[Repository] Successfully deleted certificate with ID: {id}");
                
                // Remove the certificate from the collection
                var certificate = Certificates.FirstOrDefault(c => c.Id == id);
                if (certificate != null)
                {
                    Certificates.Remove(certificate);
                }
                
                return true;
            }
            else
            {
                Debug.WriteLine("[Repository] Failed to delete certificate");
                return false;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception deleting certificate: {ex.Message}");
            return false;
        }
    }

    public static async Task LoadUserCertificatesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading certificates for user: {userId}");
            var certificates = await _apiClient.GetUserCertificatesAsync(userId);
            
            if (certificates != null)
            {
                Certificates.Clear();
                foreach (var certificate in certificates)
                {
                    Certificates.Add(certificate);
                }
                Debug.WriteLine($"[Repository] Successfully loaded {certificates.Count} certificates");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading certificates: {ex.Message}");
        }
    }

    public static async Task<List<Certificate>?> GetExpiringCertificatesAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Repository] Loading expiring certificates for user: {userId}");
            var certificates = await _apiClient.GetExpiringCertificatesAsync(userId);
            
            if (certificates != null)
            {
                Debug.WriteLine($"[Repository] Successfully loaded {certificates.Count} expiring certificates");
                return certificates;
            }
            else
            {
                return new List<Certificate>();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Repository] Exception loading expiring certificates: {ex.Message}");
            return new List<Certificate>();
        }
    }
}