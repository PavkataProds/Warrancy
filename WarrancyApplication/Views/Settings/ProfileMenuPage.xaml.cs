using System.ComponentModel;
using WarrancyApplication.Services;
using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Settings;

public partial class ProfileMenuPage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService;
    private readonly UserApiClient _userApiClient;
    private readonly SubscriptionApiClient _subscriptionApiClient;
    private UserInfo? _currentUser;
    private string _userName = "Loading...";
    private string _userEmail = "Loading...";
    private string _appVersion = "1.0.0";
    private bool _isPremium = false;
    
    public string UserName
    {
        get => _userName;
        set
        {
            _userName = value;
            OnPropertyChanged(nameof(UserName));
        }
    }

    public string UserEmail
    {
        get => _userEmail;
        set
        {
            _userEmail = value;
            OnPropertyChanged(nameof(UserEmail));
        }
    }

    public string AppVersion
    {
        get => _appVersion;
        set
        {
            _appVersion = value;
            OnPropertyChanged(nameof(AppVersion));
        }
    }

    public bool IsPremium
    {
        get => _isPremium;
        set
        {
            _isPremium = value;
            OnPropertyChanged(nameof(IsPremium));
            OnPropertyChanged(nameof(IsNotPremium));
        }
    }

    // Inverse property for binding
    public bool IsNotPremium => !IsPremium;

    public ProfileMenuPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        _userApiClient = new UserApiClient();
        _subscriptionApiClient = new SubscriptionApiClient();
        BindingContext = this;
        LoadUserProfile();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Refresh subscription status every time the page appears
        // (e.g., returning from SubscriptionTestPage after granting/removing PRO)
        await LoadSubscriptionStatusAsync();
    }

    private async void LoadUserProfile()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Loading user profile...");
            
            // Get email from SecureStorage first (this is the authoritative source from login)
            var storedEmail = await _authService.GetUserEmailAsync();
            var storedName = await _authService.GetUserNameAsync();
            var userId = await _authService.GetUserIdAsync();
            
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Stored credentials: {storedName} ({storedEmail})");
            
            // Try to get user info from API
            _currentUser = await _userApiClient.GetCurrentUserAsync();

            if (_currentUser != null)
            {
                System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] API returned: {_currentUser.Name} ({_currentUser.Email})");
                
                // IMPORTANT: If stored email is different from API email, prefer stored email
                // This handles the case where Google login gives us the real email, but backend has the Entra internal email
                if (!string.IsNullOrEmpty(storedEmail) && 
                    storedEmail != _currentUser.Email &&
                    !storedEmail.EndsWith("@warrancy.onmicrosoft.com"))
                {
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Email mismatch detected!");
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Stored (from login): {storedEmail}");
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] API (from backend): {_currentUser.Email}");
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Using stored email as it's from the identity provider");
                    
                    // Update the current user object with the correct email
                    _currentUser.Email = storedEmail;
                }
                
                UserName = _currentUser.Name;
                UserEmail = _currentUser.Email;
                System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Final display: {UserName} ({UserEmail})");
            }
            else
            {
                // Fallback to MSAL token claims
                UserName = storedName ?? "User";
                UserEmail = storedEmail ?? "Not available";
                
                // Create a temporary user object from MSAL claims
                if (userId.HasValue && !string.IsNullOrEmpty(storedName) && !string.IsNullOrEmpty(storedEmail))
                {
                    _currentUser = new UserInfo
                    {
                        Id = userId.Value,
                        Name = storedName,
                        Email = storedEmail
                    };
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Created user from stored credentials: {UserName} ({UserEmail})");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Warning: Could not create user object from stored credentials");
                }
            }
            
            // Load premium status from subscription API
            await LoadSubscriptionStatusAsync();
            
            AppVersion = "1.0.0";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error loading user profile: {ex.Message}");
            UserName = "Error loading";
            UserEmail = "Error loading";
        }
    }

    #region Profile Actions
    
    private async void OnEditProfileClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Edit Profile clicked");
            
            if (_currentUser == null)
            {
                await DisplayAlert("Error", "User information not loaded. Please refresh the page and try again.", "OK");
                LoadUserProfile(); // Try to reload
                return;
            }
            
            var action = await DisplayActionSheet(
                "Edit Profile Options", 
                "Cancel", 
                null,
                "Change Display Name",
                "Change Profile Photo (Coming Soon)",
                "Update Bio (Coming Soon)",
                "Delete Account"
            );

            switch (action)
            {
                case "Change Display Name":
                    await EditDisplayName();
                    break;
                    
                case "Change Profile Photo (Coming Soon)":
                    await DisplayAlert("Profile Photo", "Profile photo upload functionality coming soon!\n\nYou'll be able to upload custom profile pictures.", "OK");
                    break;
                    
                case "Update Bio (Coming Soon)":
                    await DisplayAlert("Bio", "Bio update functionality coming soon!\n\nYou'll be able to add a personal bio to your profile.", "OK");
                    break;
                    
                case "Delete Account":
                    await DeleteAccountWithConfirmation();
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnEditProfileClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while editing profile.", "OK");
        }
    }

    private async Task EditDisplayName()
    {
        try
        {
            if (_currentUser == null)
            {
                await DisplayAlert("Error", "User information not loaded. Please try again.", "OK");
                LoadUserProfile(); // Try to reload
                return;
            }

            var currentName = _currentUser.Name;
            var newName = await DisplayPromptAsync(
                "Edit Display Name",
                $"Enter your new display name:\n\nEmail (cannot be changed): {_currentUser.Email}\nManaged by Microsoft Entra",
                "Save",
                "Cancel",
                placeholder: "Your name",
                initialValue: currentName,
                maxLength: 100
            );

            // User cancelled or entered empty name
            if (string.IsNullOrWhiteSpace(newName) || newName == currentName)
                return;

            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Updating name from '{currentName}' to '{newName}'");

            // Show loading
            UserName = "Updating...";

            // Update the user object
            _currentUser.Name = newName.Trim();

            // Send update to backend
            var success = await _userApiClient.UpdateUserAsync(_currentUser);

            if (success)
            {
                System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Name updated successfully");
                UserName = newName.Trim();
                await DisplayAlert("Success", "Your display name has been updated successfully!", "OK");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Failed to update name");
                UserName = currentName; // Revert
                _currentUser.Name = currentName; // Revert object
                await DisplayAlert("Error", "Failed to update your name. Please try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error updating name: {ex.Message}");
            await DisplayAlert("Error", $"An error occurred: {ex.Message}", "OK");
            
            // Reload user info to ensure consistency
            LoadUserProfile();
        }
    }

    private async Task DeleteAccountWithConfirmation()
    {
        try
        {
            var userEmail = _currentUser?.Email ?? await _authService.GetUserEmailAsync() ?? "your account";
            var userName = _currentUser?.Name ?? await _authService.GetUserNameAsync() ?? "User";

            // First confirmation
            var confirm1 = await DisplayAlert(
                "Delete Account Permanently",
                $"You are about to permanently delete:\n\n" +
                $"Name: {userName}\n" +
                $"Email: {userEmail}\n\n" +
                "This will delete:\n" +
                "- All your warranties\n" +
                "- All your certificates\n" +
                "- All your invoices\n" +
                "- All your contracts\n" +
                "- All uploaded images\n" +
                "- Your account from the backend\n" +
                "- Your sign-in data\n\n" +
                "WARNING: THIS CANNOT BE UNDONE!\n\n" +
                "Are you absolutely sure?",
                "Continue",
                "Cancel"
            );

            if (!confirm1)
                return;

            // Second confirmation
            var confirmText = await DisplayPromptAsync(
                "Final Confirmation",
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

            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] User confirmed account deletion for: {userEmail}");

            // Get user ID
            var userId = await _authService.GetUserIdAsync();

            if (userId.HasValue)
            {
                // Delete all documents
                System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Deleting all user documents...");
                await DeleteAllUserDocuments(userId.Value);

                // Delete user account
                System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Deleting user account...");
                await _userApiClient.DeleteUserAsync(userId.Value);
            }

            // Clear MSAL cache
            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            foreach (var account in accounts)
            {
                await EntraConfig.PublicClientApp.RemoveAsync(account);
            }

            // Clear local auth
            await _authService.ClearAuthenticationAsync();

            // Clear repositories
            WarrantyRepository.Warranties.Clear();
            CertificateRepository.Certificates.Clear();
            InvoiceRepository.Invoices.Clear();
            ContractRepository.Contracts.Clear();

            await DisplayAlert(
                "Account Deleted",
                "Your account has been permanently deleted.\n\n" +
                "All documents deleted\n" +
                "Account removed from backend\n" +
                "Sign-in data cleared\n\n" +
                "Thank you for using Warrancy.",
                "OK"
            );

            Application.Current!.MainPage = new Views.Auth.LoginPage();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error during account deletion: {ex.Message}");
            await DisplayAlert("Error", $"Failed to delete account. Error: {ex.Message}", "OK");
        }
    }

    private async Task DeleteAllUserDocuments(Guid userId)
    {
        try
        {
            var deleteTasks = new List<Task>();

            foreach (var warranty in WarrantyRepository.Warranties.ToList())
                deleteTasks.Add(WarrantyRepository.DeleteWarrantyAsync(warranty.Id));

            foreach (var contract in ContractRepository.Contracts.ToList())
                deleteTasks.Add(ContractRepository.DeleteContractAsync(contract.Id));

            foreach (var invoice in InvoiceRepository.Invoices.ToList())
                deleteTasks.Add(InvoiceRepository.DeleteInvoiceAsync(invoice.Id));

            foreach (var certificate in CertificateRepository.Certificates.ToList())
                deleteTasks.Add(CertificateRepository.DeleteCertificateAsync(certificate.Id));

            await Task.WhenAll(deleteTasks);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error deleting documents: {ex.Message}");
        }
    }

    #endregion

    /// <summary>
    /// Loads the current subscription status from the backend API
    /// </summary>
    private async Task LoadSubscriptionStatusAsync()
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Loading subscription status...");
            var status = await _subscriptionApiClient.GetSubscriptionStatusAsync();

            if (status != null)
            {
                var isPremium = status.SubscriptionTier != "Free" && status.IsActive;
                System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Subscription tier: {status.SubscriptionTier}, Active: {status.IsActive}, IsPremium: {isPremium}");
                IsPremium = isPremium;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Could not load subscription status, defaulting to free");
                IsPremium = false;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error loading subscription status: {ex.Message}");
            IsPremium = false;
        }
    }

    #region Subscription Management

    private async void OnSubscriptionClicked(object sender, EventArgs e)
    {
        try
        {
            var action = await DisplayActionSheet(
                "Subscription Management", 
                "Cancel", 
                null,
                "View Plan Details",
                "Upgrade/Downgrade (Coming Soon)",
                "Billing History (Coming Soon)",
                "Cancel Subscription (Coming Soon)"
            );

            switch (action)
            {
                case "View Plan Details":
                    await ShowPlanDetails();
                    break;
                case "Upgrade/Downgrade (Coming Soon)":
                    await DisplayAlert("Upgrade/Downgrade", 
                        "Plan management coming soon!\n\n" +
                        "You'll be able to:\n" +
                        "• Upgrade to higher tiers\n" +
                        "• Downgrade to lower tiers\n" +
                        "• Compare plan features\n" +
                        "• See pricing options", 
                        "OK");
                    break;
                case "Billing History (Coming Soon)":
                    await DisplayAlert("Billing History", 
                        "Billing history coming soon!\n\n" +
                        "You'll be able to view:\n" +
                        "• Past invoices\n" +
                        "• Payment methods\n" +
                        "• Transaction history\n" +
                        "• Download receipts", 
                        "OK");
                    break;
                case "Cancel Subscription (Coming Soon)":
                    await DisplayAlert("Cancel Subscription", 
                        "Subscription cancellation coming soon!\n\n" +
                        "We hope you're enjoying Warrancy Premium!\n" +
                        "If you have feedback, please contact support.", 
                        "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error: {ex.Message}");
            await DisplayAlert("Error", "An error occurred.", "OK");
        }
    }

    private async Task ShowPlanDetails()
    {
        var planInfo = IsPremium 
            ? "Premium Plan\n\n" +
              "Active Features:\n\n" +
              "? Document Scanning with OCR\n" +
              "  - Smart text recognition\n" +
              "  - Auto-fill document fields\n\n" +
              "? Template Library Access\n" +
              "  - Pre-built templates\n" +
              "  - Custom template creation\n\n" +
              "? Unlimited Cloud Storage\n" +
              "  - Store unlimited documents\n" +
              "  - High-resolution images\n\n" +
              "? Ad-Free Experience\n" +
              "  - No advertisements\n" +
              "  - Clean, distraction-free UI\n\n" +
              "? Priority Support\n" +
              "  - 24/7 customer service\n" +
              "  - Faster response times\n\n" +
              "Status: Active\n" +
              "Renewal: Monthly (Auto-renew)"
            : "Free Plan\n\n" +
              "Available Features:\n\n" +
              "? Basic document management\n" +
              "? Up to 50 documents\n" +
              "? 100MB storage\n" +
              "? Standard support\n\n" +
              "Upgrade to Premium for:\n\n" +
              "? Document scanning\n" +
              "? Template library\n" +
              "? Unlimited storage\n" +
              "? Ad-free experience\n" +
              "? Priority support";

        await DisplayAlert("Plan Details", planInfo, "OK");
    }

    #endregion

    #region Account Management

    private async void OnAccountSettingsClicked(object sender, EventArgs e)
    {
        try
        {
            var action = await DisplayActionSheet(
                "Account Settings", 
                "Cancel", 
                null,
                "Edit Profile",
                "Remove Cached Account",
                "Data & Storage", 
                "Linked Accounts (Coming Soon)",
                "Subscription Management"
            );

            switch (action)
            {
                case "Edit Profile":
                    OnEditProfileClicked(sender, e);
                    break;
                case "Remove Cached Account":
                    await RemoveCachedAccountWithConfirmation();
                    break;
                case "Data & Storage":
                    OnStorageClicked(sender, e);
                    break;
                case "Linked Accounts (Coming Soon)":
                    await DisplayAlert("Linked Accounts", "Coming soon!", "OK");
                    break;
                case "Subscription Management":
                    OnSubscriptionClicked(sender, e);
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error: {ex.Message}");
            await DisplayAlert("Error", "An error occurred.", "OK");
        }
    }

    private async Task RemoveCachedAccountWithConfirmation()
    {
        try
        {
            var userEmail = _currentUser?.Email ?? await _authService.GetUserEmailAsync() ?? "current account";

            var confirm = await DisplayAlert(
                "Remove Cached Account",
                $"Remove '{userEmail}' from device cache?\n\nAccount will still exist in Microsoft Entra.",
                "Remove",
                "Cancel"
            );

            if (!confirm)
                return;

            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            foreach (var account in accounts)
                await EntraConfig.PublicClientApp.RemoveAsync(account);

            await _authService.ClearAuthenticationAsync();

            await DisplayAlert("Success", "Cached account removed.", "OK");
            Application.Current!.MainPage = new Views.Auth.LoginPage();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error: {ex.Message}");
            await DisplayAlert("Error", $"Failed: {ex.Message}", "OK");
        }
    }

    private async void OnSecurityClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Security & Privacy", 
            "Security settings coming soon!\n\n" +
            "Features in development:\n" +
            "• Two-factor authentication\n" +
            "• Password management\n" +
            "• Privacy controls\n" +
            "• Data encryption settings\n" +
            "• Login history", 
            "OK");
    }

    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        try
        {
            await Navigation.PushAsync(new NotificationPreferencesPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error navigating to NotificationPreferencesPage: {ex.Message}");
            await DisplayAlert("Error", "Could not open notification preferences.", "OK");
        }
    }

    #endregion

    #region App Settings

    private async void OnThemeClicked(object sender, EventArgs e)
    {
        var action = await DisplayActionSheet("Theme & Appearance", "Cancel", null, "Light", "Dark", "System Default");
        
        if (action == "Light") 
        {
            Application.Current!.UserAppTheme = AppTheme.Light;
            await DisplayAlert("Theme Changed", "Light theme applied", "OK");
        }
        else if (action == "Dark") 
        {
            Application.Current!.UserAppTheme = AppTheme.Dark;
            await DisplayAlert("Theme Changed", "Dark theme applied", "OK");
        }
        else if (action == "System Default") 
        {
            Application.Current!.UserAppTheme = AppTheme.Unspecified;
            await DisplayAlert("Theme Changed", "Following system theme", "OK");
        }
    }

    private async void OnLanguageClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Language & Region", 
            "Language settings coming soon!\n\n" +
            "Features in development:\n" +
            "• Multiple language support\n" +
            "• Date format preferences\n" +
            "• Currency settings\n" +
            "• Time zone configuration", 
            "OK");
    }

    private async void OnStorageClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Storage & Data", 
            "Storage management coming soon!\n\n" +
            "Features in development:\n" +
            "• Storage usage analytics\n" +
            "• Cache management\n" +
            "• Automatic backup\n" +
            "• Offline data sync\n" +
            "• Export documents", 
            "OK");
    }

    #endregion

    #region Support

    private async void OnSubscriptionTestClicked(object sender, EventArgs e)
    {
        try
        {
            await Navigation.PushAsync(new SubscriptionTestPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error navigating to SubscriptionTestPage: {ex.Message}");
            await DisplayAlert("Error", "Could not open Subscription Test Panel.", "OK");
        }
    }

    private async void OnHelpClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Help Center", 
            "Help center coming soon!\n\n" +
            "Resources in development:\n" +
            "• Getting started guide\n" +
            "• Video tutorials\n" +
            "• FAQs\n" +
            "• Troubleshooting tips\n" +
            "• User documentation", 
            "OK");
    }

    private async void OnContactClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Contact Support", 
            "Contact support coming soon!\n\n" +
            "Support channels in development:\n" +
            "• Email support\n" +
            "• Live chat\n" +
            "• Phone support\n" +
            "• Submit ticket\n" +
            "• Community forum", 
            "OK");
    }

    private async void OnAboutClicked(object sender, EventArgs e)
    {
        await DisplayAlert("About Warrancy", 
            $"Warrancy v{AppVersion}\n\n" +
            "Modern Document Management\n" +
            "Built with .NET MAUI\n" +
            "Powered by Azure Cloud\n\n" +
            "© 2024 Warrancy Team\n\n" +
            "Terms of Service\n" +
            "Privacy Policy\n" +
            "Open Source Licenses", 
            "OK");
    }

    #endregion

    #region Authentication

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        // Use custom styled sign out confirmation dialog
        var dialog = new Views.Shared.SignOutConfirmDialog();
        await Navigation.PushModalAsync(dialog, animated: false);
        
        bool result = await dialog.ShowAsync();
        await Navigation.PopModalAsync(animated: false);
        
        if (result)
        {
            await _authService.SignOutAsync();
            Application.Current!.MainPage = new Views.Auth.LoginPage();
        }
    }

    #endregion

    #region INotifyPropertyChanged

    public new event PropertyChangedEventHandler? PropertyChanged;
    
    protected new virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    #endregion
}
