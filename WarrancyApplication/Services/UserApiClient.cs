using System.Diagnostics;
using System.Text.Json;
using System.Net.Http.Json;
using System.Net;

namespace WarrancyApplication.Services;

public class UserApiClient : BaseApiClient
{
    public UserApiClient() : base()
    {
    }

    public async Task<UserInfo?> GetCurrentUserAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Getting current user from API");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync("api/users/me");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var user = JsonSerializer.Deserialize<UserInfo>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved user: {user?.Name}");
                return user;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return null;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting user: {response.StatusCode}");
                return null;
            }
        }
        catch (TaskCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Request cancelled in GetCurrentUserAsync: {ex.Message}");
            return null;
        }
        catch (OperationCanceledException ex)
        {
            Debug.WriteLine($"[Frontend] Operation cancelled in GetCurrentUserAsync: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetCurrentUserAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return null;
        }
    }

    public async Task<UserInfo?> GetUserByIdAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Getting user by ID: {userId}");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync($"api/users/{userId}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var user = JsonSerializer.Deserialize<UserInfo>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Successfully retrieved user: {user?.Name} ({user?.Email})");
                return user;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                return null;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error getting user: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetUserByIdAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            return null;
        }
    }

    public async Task<bool> UpdateUserAsync(UserInfo user)
    {
        try
        {
            Debug.WriteLine("[Frontend] Preparing to update user:");
            Debug.WriteLine($"[Frontend] ID: {user.Id}");
            Debug.WriteLine($"[Frontend] Name: {user.Name}");
            Debug.WriteLine($"[Frontend] Email: {user.Email} (will not be sent to backend)");

            await EnsureAuthenticatedAsync();

            // Create a clean DTO for the update - EXCLUDE EMAIL since it's immutable
            // The backend will preserve the existing email automatically
            var updateDto = new
            {
                id = user.Id,
                // email is NOT included - backend will preserve it from database
                name = user.Name,
                profilePictureUrl = user.ProfilePictureUrl
            };

            var json = JsonSerializer.Serialize(updateDto, _jsonOptions);
            Debug.WriteLine($"[Frontend] Request JSON (without email): {json}");

            var response = await _client.PutAsJsonAsync($"api/users/{user.Id}", updateDto, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] User updated successfully");
                
                // Update the stored name in SecureStorage so HomePage greeting reflects the change
                var authService = AuthenticationService.Instance;
                var currentEmail = await authService.GetUserEmailAsync();
                var currentUserId = await authService.GetUserIdAsync();
                var currentProvider = await authService.GetAuthProviderAsync();
                var currentToken = await authService.GetAuthTokenAsync();
                
                if (!string.IsNullOrEmpty(currentEmail) && currentUserId.HasValue && 
                    !string.IsNullOrEmpty(currentProvider) && !string.IsNullOrEmpty(currentToken))
                {
                    // Re-save authentication with updated name
                    await authService.SaveAuthenticationAsync(
                        currentToken,
                        currentUserId.Value,
                        user.Name, // Updated name
                        currentEmail,
                        currentProvider
                    );
                    Debug.WriteLine($"[Frontend] Updated stored user name to: {user.Name}");
                }
                
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error updating user: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in UpdateUserAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in UpdateUserAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in UpdateUserAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteUserAsync(Guid id)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Deleting user with ID: {id}");
            await EnsureAuthenticatedAsync();

            var response = await _client.DeleteAsync($"api/users/{id}");
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] Response Content: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                Debug.WriteLine($"[Frontend] User deleted successfully");
                return true;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Authentication required - 401 Unauthorized");
                throw new UnauthorizedAccessException("Authentication required. Please log in.");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error deleting user: {response.StatusCode}");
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
            Debug.WriteLine($"[Frontend] Request was cancelled in DeleteUserAsync: {ex.Message}");
            return false;
        }
        catch (OperationCanceledException ex)
        {
            // Handle general operation cancellation gracefully
            Debug.WriteLine($"[Frontend] Operation was cancelled in DeleteUserAsync: {ex.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in DeleteUserAsync: {ex.Message}");
            Debug.WriteLine($"[Frontend] Stack trace: {ex.StackTrace}");
            throw new Exception($"An unexpected error occurred: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Marks the tutorial as seen for the current user in the backend database.
    /// This is cross-device: once set, the tutorial won't show on any device.
    /// </summary>
    public async Task<bool> MarkTutorialSeenAsync(Guid userId)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Marking tutorial as seen for user: {userId}");
            await EnsureAuthenticatedAsync();

            var dto = new { Id = userId, HasSeenTutorial = true };
            var response = await _client.PutAsJsonAsync($"api/users/{userId}", dto);
            Debug.WriteLine($"[Frontend] MarkTutorialSeen response: {response.StatusCode}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in MarkTutorialSeenAsync: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Explicitly registers the current user in the database using MSAL-provided data.
    /// Called as a fallback when GetCurrentUserAsync returns null (common with Apple Sign In
    /// where the access token may lack email/name claims that MSAL has in the ID token).
    /// </summary>
    public async Task<UserInfo?> RegisterMeAsync(string name, string email, string provider)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Explicitly registering user: {name} ({email}) [{provider}]");
            await EnsureAuthenticatedAsync();

            var dto = new { name, email, provider };
            var response = await _client.PostAsJsonAsync("api/users/me", dto, _jsonOptions);
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] RegisterMe Response: {response.StatusCode} - {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var user = JsonSerializer.Deserialize<UserInfo>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] User registered/returned: {user?.Name} ({user?.Email})");
                return user;
            }

            Debug.WriteLine($"[Frontend] RegisterMe failed: {response.StatusCode} - {responseContent}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in RegisterMeAsync: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Fixes the user's email in the backend when it's a placeholder Entra internal email.
    /// This is needed for Google federated users whose real email isn't in the access token.
    /// </summary>
    public async Task<bool> FixEmailAsync(string realEmail)
    {
        try
        {
            Debug.WriteLine($"[Frontend] Fixing email to: {realEmail}");
            await EnsureAuthenticatedAsync();

            var dto = new { email = realEmail };
            var response = await _client.PatchAsync("api/users/me/email",
                JsonContent.Create(dto, options: _jsonOptions));
            var responseContent = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"[Frontend] FixEmail Response Status: {response.StatusCode}");
            Debug.WriteLine($"[Frontend] FixEmail Response Content: {responseContent}");

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in FixEmailAsync: {ex.Message}");
            return false;
        }
    }
}

/// <summary>
/// DTO for user information
/// </summary>
public class UserInfo
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public string? ExternalProvider { get; set; }
    public string? ExternalProviderId { get; set; }
    public bool HasSeenTutorial { get; set; }
}
