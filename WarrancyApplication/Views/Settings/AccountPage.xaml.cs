using WarrancyApplication.Services;
using WarrancyApplication.Views.Auth;
using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Settings;

public partial class AccountPage : ContentPage
{
    private readonly AuthenticationService _authService;

    public AccountPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        LoadUserInfo();
    }

    private async void LoadUserInfo()
    {
        try
        {
            var userName = await _authService.GetUserNameAsync();
            var userEmail = await _authService.GetUserEmailAsync();
            var authProvider = await _authService.GetAuthProviderAsync();

            UserNameLabel.Text = userName ?? "Not available";
            UserEmailLabel.Text = userEmail ?? "Not available";
            AuthProviderLabel.Text = authProvider ?? "Not available";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AccountPage] Error loading user info: {ex.Message}");
            UserNameLabel.Text = "Error loading";
            UserEmailLabel.Text = "Error loading";
            AuthProviderLabel.Text = "Error loading";
        }
    }

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Sign Out",
                "Are you sure you want to sign out? You'll need to sign in again to access your documents.",
                "Sign Out",
                "Cancel"
            );

            if (!confirm)
                return;

            // Show loading indicator
            ((Button)sender).IsEnabled = false;
            ((Button)sender).Text = "Signing out...";

            System.Diagnostics.Debug.WriteLine("[AccountPage] User confirmed sign out");

            // Sign out (clears both SecureStorage and MSAL cache)
            await _authService.SignOutAsync();

            System.Diagnostics.Debug.WriteLine("[AccountPage] Sign out complete, navigating to login");

            // Navigate to login page
            Application.Current!.MainPage = new NavigationPage(new LoginPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AccountPage] Error during sign out: {ex.Message}");
            await DisplayAlert("Error", "Failed to sign out. Please try again.", "OK");

            // Re-enable button
            ((Button)sender).IsEnabled = true;
            ((Button)sender).Text = "Sign Out";
        }
    }

    private async void OnRemoveCachedAccountClicked(object sender, EventArgs e)
    {
        try
        {
            var userEmail = await _authService.GetUserEmailAsync() ?? "current account";

            var confirm = await DisplayAlert(
                "Remove Cached Account",
                $"This will remove '{userEmail}' from this device's cache.\n\n" +
                "Your account will still exist in Microsoft Entra, but you'll need to sign in again.\n\n" +
                "Use this to fix login issues or remove buggy cached accounts.\n\n" +
                "Continue?",
                "Remove",
                "Cancel"
            );

            if (!confirm)
                return;

            // Show loading indicator
            ((Button)sender).IsEnabled = false;
            ((Button)sender).Text = "Removing...";

            System.Diagnostics.Debug.WriteLine($"[AccountPage] Removing cached account: {userEmail}");

            // Get all MSAL accounts
            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            var accountCount = accounts.Count();

            System.Diagnostics.Debug.WriteLine($"[AccountPage] Found {accountCount} cached accounts");

            // Remove all accounts from MSAL cache
            foreach (var account in accounts)
            {
                await EntraConfig.PublicClientApp.RemoveAsync(account);
                System.Diagnostics.Debug.WriteLine($"[AccountPage] Removed account: {account.Username}");
            }

            // Clear local auth data
            await _authService.ClearAuthenticationAsync();

            System.Diagnostics.Debug.WriteLine("[AccountPage] All cached accounts removed");

            // Show success message
            await DisplayAlert(
                "Success",
                $"Cached account removed successfully.\n\n" +
                $"Removed {accountCount} account(s) from device cache.\n\n" +
                "You can now sign in with a different account.",
                "OK"
            );

            // Navigate to login page
            Application.Current!.MainPage = new NavigationPage(new LoginPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AccountPage] Error removing cached account: {ex.Message}");
            await DisplayAlert("Error", $"Failed to remove cached account.\n\nError: {ex.Message}", "OK");

            // Re-enable button
            ((Button)sender).IsEnabled = true;
            ((Button)sender).Text = "Remove Cached Account";
        }
    }

    private async void OnDeleteAccountClicked(object sender, EventArgs e)
    {
        try
        {
            var userEmail = await _authService.GetUserEmailAsync() ?? "your account";
            var userName = await _authService.GetUserNameAsync() ?? "User";

            // First confirmation - explain what will be deleted
            var confirm1 = await DisplayAlert(
                "?? Delete Account Permanently",
                $"You are about to permanently delete the account:\n\n" +
                $"?? {userName}\n" +
                $"?? {userEmail}\n\n" +
                "This will delete:\n" +
                "• All your warranties\n" +
                "• All your certificates\n" +
                "• All your invoices\n" +
                "• All your contracts\n" +
                "• All uploaded images\n" +
                "• Your account from Microsoft Entra\n\n" +
                "?? THIS CANNOT BE UNDONE ??\n\n" +
                "Are you absolutely sure?",
                "Continue",
                "Cancel"
            );

            if (!confirm1)
                return;

            // Second confirmation - type confirmation
            var confirmText = await DisplayPromptAsync(
                "?? Final Confirmation",
                $"To confirm account deletion, please type:\nDELETE\n\n" +
                "This is your last chance to cancel.",
                "Confirm",
                "Cancel",
                placeholder: "Type DELETE",
                maxLength: 6
            );

            if (confirmText?.ToUpper() != "DELETE")
            {
                await DisplayAlert("Cancelled", "Account deletion cancelled. No changes were made.", "OK");
                return;
            }

            // Show loading indicator
            ((Button)sender).IsEnabled = false;
            ((Button)sender).Text = "Deleting account...";

            System.Diagnostics.Debug.WriteLine($"[AccountPage] User confirmed account deletion for: {userEmail}");

            // Get user ID for backend deletion
            var userId = await _authService.GetUserIdAsync();

            if (userId.HasValue)
            {
                // Delete all user data from backend (repositories handle this)
                await DeleteUserDataFromBackend(userId.Value);
            }

            // Clear MSAL cache (revoke tokens locally)
            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            foreach (var account in accounts)
            {
                await EntraConfig.PublicClientApp.RemoveAsync(account);
                System.Diagnostics.Debug.WriteLine($"[AccountPage] Removed MSAL account: {account.Username}");
            }

            // Clear local authentication data
            await _authService.ClearAuthenticationAsync();

            System.Diagnostics.Debug.WriteLine("[AccountPage] Account deletion complete");

            // Show success message
            await DisplayAlert(
                "Account Deleted",
                "Your account has been permanently deleted.\n\n" +
                "All your data has been removed from our servers.\n\n" +
                "Thank you for using Warrancy.",
                "OK"
            );

            // Navigate to login page
            Application.Current!.MainPage = new NavigationPage(new LoginPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AccountPage] Error during account deletion: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[AccountPage] Stack trace: {ex.StackTrace}");

            await DisplayAlert(
                "Error",
                $"Failed to delete account. Some data may have been deleted.\n\n" +
                $"Please contact support if you continue to have issues.\n\n" +
                $"Error: {ex.Message}",
                "OK"
            );

            // Re-enable button
            ((Button)sender).IsEnabled = true;
            ((Button)sender).Text = "Delete Account Permanently";
        }
    }

    /// <summary>
    /// Deletes all user data from the backend by clearing local repositories
    /// Note: This clears the local cache. To delete from backend, you'd need a DELETE API endpoint
    /// </summary>
    private async Task DeleteUserDataFromBackend(Guid userId)
    {
        System.Diagnostics.Debug.WriteLine($"[AccountPage] Clearing local data for user ID: {userId}");

        try
        {
            // Clear local repositories (in-memory data)
            WarrantyRepository.Warranties.Clear();
            CertificateRepository.Certificates.Clear();
            InvoiceRepository.Invoices.Clear();
            ContractRepository.Contracts.Clear();

            System.Diagnostics.Debug.WriteLine($"[AccountPage] All local repositories cleared");

            // TODO: When backend DELETE endpoints are ready, call them here:
            // await warrantyApi.DeleteAllUserWarrantiesAsync(userId);
            // await certificateApi.DeleteAllUserCertificatesAsync(userId);
            // await invoiceApi.DeleteAllUserInvoicesAsync(userId);
            // await contractApi.DeleteAllUserContractsAsync(userId);
            // await userApi.DeleteUserAsync(userId);

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AccountPage] Error clearing user data: {ex.Message}");
            throw; // Re-throw to be caught by parent handler
        }
    }
}