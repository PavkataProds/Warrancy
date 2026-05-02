using System.ComponentModel;
using WarrancyApplication.Helpers;
using WarrancyApplication.Services;
using WarrancyApplication.Models;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Settings;

public partial class ProfileMenuPage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService;
    private readonly UserApiClient _userApiClient;
    private readonly SubscriptionApiClient _subscriptionApiClient;
    private readonly SupportTicketApiClient _supportTicketApiClient;
    private UserInfo? _currentUser;
    private string _userName = "Loading...";
    private string _userEmail = "Loading...";
    private string _appVersion = "1.0";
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

    private string _userAvatar = "user.png";
    public string UserAvatar
    {
        get => _userAvatar;
        set
        {
            _userAvatar = value;
            OnPropertyChanged(nameof(UserAvatar));
        }
    }

    public ProfileMenuPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        _userApiClient = new UserApiClient();
        _subscriptionApiClient = new SubscriptionApiClient();
        _supportTicketApiClient = new SupportTicketApiClient();
        BindingContext = this;
        LoadUserProfile();

        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private readonly LocalizationService _loc = LocalizationService.Instance;

    private void ApplyLocalization()
    {
        SettingsLabel.Text = _loc["Profile_AppSettings"];
        MembershipLabel.Text = _loc["Profile_Subscription"];
        MembershipSubLabel.Text = _loc["Profile_SubViewPlan"];
        NotificationsLabel.Text = _loc["Profile_Notifications"];
        NotificationsSubLabel.Text = _loc["Profile_ManageAlerts"];
        LanguageLabel.Text = _loc["Profile_Language"];
        LanguageSubLabel.Text = _loc["Profile_LanguageSub"];
        StorageMenuLabel.Text = _loc["Profile_Storage"];
        StorageMenuSubLabel.Text = _loc["Profile_ManageData"];
        HelpSupportLabel.Text = _loc["Profile_HelpSupport"];
        HelpCenterLabel.Text = _loc["Profile_HelpCenter"];
        HelpCenterSubLabel.Text = _loc["Profile_HelpSub"];
        AboutLabel.Text = _loc["Profile_About"];
        AboutSubLabel.Text = _loc["Profile_AboutSub"];
        TermsLabel.Text = _loc["Profile_Terms"];
        TermsSubLabel.Text = _loc["Profile_TermsSub"];
        PrivacyLabel.Text = _loc["Profile_Privacy"];
        PrivacySubLabel.Text = _loc["Profile_PrivacySub"];
        SignOutLabel.Text = _loc["Profile_SignOut"];

        FreePlanBadgeLabel.Text = _loc["Profile_FreeBadge"];
        PremiumBadgeLabel.Text = _loc["Profile_PremiumBadge"];
        UpgradeToPremiumLabel.Text = _loc["Profile_UpgradeToPremium"];
        UnlockFeaturesLabel.Text = _loc["Profile_UnlockFeatures"];
        Feature_AIScanLabel.Text = _loc["Profile_FeatureAIScanning"];
        Feature_TemplatesLabel.Text = _loc["Profile_FeatureTemplates"];
        Feature_StorageLabel.Text = _loc["Profile_FeatureStorage"];
        Feature_AdFreeLabel.Text = _loc["Profile_FeatureAdFree"];
        Feature_SupportLabel.Text = _loc["Profile_FeatureSupport"];
        UpgradeNowLabel.Text = _loc["Profile_UpgradeNow"];
        SupportTicketHeaderLabel.Text = _loc["Profile_SupportTicket"];
        SupportMessageEditor.Placeholder = _loc["Profile_SupportHint"];
        SubmitTicketLabel.Text = _loc["Profile_SubmitTicket"];
        AttachImageLabel.Text = _loc["Profile_AttachImage"];
        VersionLabel.Text = string.Format(_loc["Profile_Version"], AppVersion);

        // Subscription overlay labels (wired here so they're correct before the overlay opens)
        SubscriptionDialogTitle.Text = _loc["Profile_Subscription"];
        SubscriptionDialogMessage.Text = _loc["Profile_SubViewPlan"];
        SubOverlayViewPlanLabel.Text = _loc["Sub_ViewPlanDetails"];
        SubOverlayUpgradeLabel.Text = _loc["Profile_UpgradeToPremium"];
        SubOverlayRemoveLabel.Text = _loc["Sub_RemoveSub"];
        SubOverlayCancelLabel.Text = _loc["Alert_Cancel"];

        // Sign-out overlay labels
        SignOutDialogTitle.Text          = _loc["Profile_SignOut"];
        SignOutDialogMessage.Text        = _loc["Profile_SignOutConfirm"];
        SignOutDialogConfirmLabel.Text   = _loc["Profile_SignOut"];
        SignOutDialogCancelLabel.Text    = _loc["Alert_Cancel"];
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Refresh subscription status every time the page appears
        await LoadSubscriptionStatusAsync();
    }

    private async void LoadUserProfile()
    {
        try
        {
            // Restore persisted avatar immediately
            UserAvatar = Preferences.Get("user_avatar", "user.png");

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

                // Sync avatar from backend (source of truth) and cache locally
                if (!string.IsNullOrEmpty(_currentUser.ProfilePictureUrl))
                {
                    UserAvatar = _currentUser.ProfilePictureUrl;
                    Preferences.Set("user_avatar", _currentUser.ProfilePictureUrl);
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Avatar loaded from API: {_currentUser.ProfilePictureUrl}");
                }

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
            
            AppVersion = "1.0";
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
            
#if ANDROID
            var sheet = new Views.Settings.EditProfileSheet();
            await Navigation.PushModalAsync(sheet, animated: false);
            while (Navigation.ModalStack.Contains(sheet))
                await Task.Delay(50);
            var selectedAction = sheet.SelectedAction;
#else
            var action = await DisplayActionSheet(_loc["EditProfile_Title"], _loc["EditProfile_Cancel"], null, _loc["EditProfile_ChangeName"], _loc["EditProfile_ChangePhoto"], _loc["EditProfile_DeleteAccount"]);
            var selectedAction = action == _loc["EditProfile_ChangeName"]    ? Views.Settings.EditProfileSheet.ProfileAction.ChangeDisplayName
                               : action == _loc["EditProfile_ChangePhoto"]   ? Views.Settings.EditProfileSheet.ProfileAction.ChangeProfilePhoto
                               : action == _loc["EditProfile_DeleteAccount"] ? Views.Settings.EditProfileSheet.ProfileAction.DeleteAccount
                               : Views.Settings.EditProfileSheet.ProfileAction.None;
#endif

            switch (selectedAction)
            {
                case Views.Settings.EditProfileSheet.ProfileAction.ChangeDisplayName:
                    await EditDisplayName();
                    break;

                case Views.Settings.EditProfileSheet.ProfileAction.ChangeProfilePhoto:
                    await OpenAvatarPicker();
                    break;

                case Views.Settings.EditProfileSheet.ProfileAction.DeleteAccount:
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

    private async Task OpenAvatarPicker()
    {
        var picker = new AvatarPickerPage(UserAvatar);
        await Navigation.PushModalAsync(picker, animated: false);

        while (Navigation.ModalStack.Contains(picker))
            await Task.Delay(50);

        if (picker.SelectedAvatar != null)
        {
            UserAvatar = picker.SelectedAvatar;
            Preferences.Set("user_avatar", UserAvatar);
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Avatar saved locally: {UserAvatar}");

            // Persist to database
            if (_currentUser != null)
            {
                try
                {
                    _currentUser.ProfilePictureUrl = UserAvatar;
                    await _userApiClient.UpdateUserAsync(_currentUser);
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Avatar saved to backend: {UserAvatar}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Failed to save avatar to backend: {ex.Message}");
                    // Local preference already saved – avatar still persists offline
                }
            }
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

    private bool _premiumAnimating = false;

    private async void OnTogglePremiumExpanded(object sender, EventArgs e)
    {
        if (_premiumAnimating) return;
        _premiumAnimating = true;

        if (PremiumExpandedSection.Opacity < 0.5)
        {
            PremiumExpandedSection.IsVisible = true;
            PremiumExpandedSection.Opacity = 0;
            await PremiumExpandedSection.FadeTo(1, 250, Easing.CubicOut);
        }
        else
        {
            await PremiumExpandedSection.FadeTo(0, 180, Easing.CubicIn);
            PremiumExpandedSection.IsVisible = false;
        }

        _premiumAnimating = false;
    }

    private async void OnUpgradeCardClicked(object sender, EventArgs e)
    {
        try
        {
            await Navigation.PushAsync(new PremiumComparisonPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Navigation to PremiumComparisonPage failed: {ex.Message}");
        }
    }

    private async void OnSubscriptionClicked(object sender, EventArgs e)
    {
        try
        {
#if ANDROID
            await ShowSubscriptionOverlayAsync();
#else
            string[] options;
            if (IsPremium)
            {
                options = new[]
                {
                    _loc["Sub_ViewPlanDetails"],
                    _loc["Sub_RemoveSub"]
                };
            }
            else
            {
                options = new[]
                {
                    _loc["Sub_ViewPlanDetails"],
                    _loc["Profile_UpgradeToPremium"],
                    _loc["Sub_RemoveSub"]
                };
            }

            var action = await DisplayActionSheet(
                _loc["Profile_Subscription"],
                _loc["Alert_Cancel"],
                null,
                options);

            if (action == _loc["Sub_ViewPlanDetails"])
                await ShowPlanDetails();
            else if (action == _loc["Profile_UpgradeToPremium"])
                await Navigation.PushAsync(new PremiumComparisonPage());
            else if (action == _loc["Sub_RemoveSub"])
                await RemoveSubscriptionAsync();
#endif
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", "An error occurred.", "OK");
        }
    }

    private async Task RemoveSubscriptionAsync()
    {
        var confirm = await this.ShowStyledConfirmAsync(
            _loc["Sub_RemoveSub"],
            _loc["Sub_RemoveConfirmMsg"],
            _loc["Sub_Remove"], _loc["Alert_Cancel"],
            isDangerous: true);
        if (!confirm) return;

        try
        {
            var authService = AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await this.ShowStyledAlertAsync("Error", "User not authenticated", "OK");
                return;
            }

            var userClient = new UserApiClient();
            var userInfo = await userClient.GetUserByIdAsync(userId.Value);
            if (userInfo == null)
            {
                await this.ShowStyledAlertAsync("Error", "Could not retrieve user information", "OK");
                return;
            }

            var success = await _subscriptionApiClient.UpdateSubscriptionAsync(userInfo.Email, "Free", null);

            if (success)
            {
                await LoadSubscriptionStatusAsync();
                await this.ShowStyledAlertAsync("Success", "Subscription removed. You are now on the Free tier.", "OK");
            }
            else
            {
                await this.ShowStyledAlertAsync("Error", "Failed to remove subscription. Please try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] RemoveSub error: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", ex.Message, "OK");
        }
    }

    private async void OnUpgradeSimulatorClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await this.ShowStyledConfirmAsync(
                "Upgrade (Simulator)",
                "This will set your account to Premium for 1 month via the backend (bypasses App Store). For testing only.",
                "Grant Premium", "Cancel");
            if (!confirm) return;

            var authService = AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await this.ShowStyledAlertAsync("Error", "User not authenticated", "OK");
                return;
            }

            var userClient = new UserApiClient();
            var userInfo = await userClient.GetUserByIdAsync(userId.Value);
            if (userInfo == null)
            {
                await this.ShowStyledAlertAsync("Error", "Could not retrieve user information", "OK");
                return;
            }

            var expiresAt = DateTime.UtcNow.AddMonths(1);
            var success = await _subscriptionApiClient.UpdateSubscriptionAsync(userInfo.Email, "Premium", expiresAt);

            if (success)
            {
                await LoadSubscriptionStatusAsync();
                await this.ShowStyledAlertAsync("Success", $"Premium granted until {expiresAt:MMM dd, yyyy}", "OK");
            }
            else
            {
                await this.ShowStyledAlertAsync("Error", "Failed to grant Premium", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] UpgradeSimulator error: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", ex.Message, "OK");
        }
    }

    private async Task ShowPlanDetails()
    {
        try
        {
            var status = await _subscriptionApiClient.GetSubscriptionStatusAsync();

            var culture = _loc.CurrentLanguage == "bg"
                ? new System.Globalization.CultureInfo("bg-BG")
                : System.Globalization.CultureInfo.InvariantCulture;

            string planInfo;
            if (status != null && status.SubscriptionTier != "Free" && status.IsActive)
            {
                var expiryLine = status.ExpiresAt.HasValue
                    ? _loc.Get("Sub_PremiumExpiry", status.ExpiresAt.Value.ToString("d MMMM yyyy", culture), status.DaysRemaining)
                    : _loc["Sub_PremiumActiveNoExpiry"];

                planInfo = _loc.Get("Sub_PremiumPlanInfo", expiryLine);
            }
            else
            {
                var usedMB = status?.Features?.StorageUsedMB ?? 0;
                var docsCount = status?.Features?.CurrentDocumentCount ?? 0;

                planInfo = _loc.Get("Sub_FreePlanInfo", docsCount, usedMB);
            }

            await this.ShowStyledAlertAsync(_loc["Sub_YourPlan"], planInfo, _loc["Alert_OK"]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] ShowPlanDetails error: {ex.Message}");
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], "Could not load subscription details.", _loc["Alert_OK"]);
        }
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
            await this.ShowStyledAlertAsync("Error", "Could not open notification preferences.", "OK");
        }
    }

    #endregion

    #region App Settings

    private async void OnLanguageClicked(object sender, EventArgs e)
    {
        try
        {
            await Navigation.PushAsync(new LanguageRegionPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error navigating to LanguageRegionPage: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", "Could not open language settings.", "OK");
        }
    }

    private async void OnStorageClicked(object sender, EventArgs e)
    {
        try
        {
            await Navigation.PushAsync(new StorageDataPage());
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error navigating to StorageDataPage: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", "Could not open storage settings.", "OK");
        }
    }

    #endregion

    #region Support

    private async void OnHelpClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new HelpPage());
    }

    private Stream? _screenshotStream;
    private string? _screenshotFileName;

    private bool _isSupportExpanded = false;
    public bool IsSupportExpanded
    {
        get => _isSupportExpanded;
        set { _isSupportExpanded = value; OnPropertyChanged(nameof(IsSupportExpanded)); }
    }

    private bool _supportAnimating = false;

    private async void OnToggleSupportExpanded(object sender, EventArgs e)
    {
        if (_supportAnimating) return;
        _supportAnimating = true;

        if (!IsSupportExpanded)
        {
            // Expand: make visible first (at opacity 0), then fade in
            IsSupportExpanded = true;
            SupportExpandedSection.IsVisible = true;
            SupportExpandedSection.Opacity = 0;
            await SupportExpandedSection.FadeTo(1, 250, Easing.CubicOut);
        }
        else
        {
            // Collapse: fade out, then hide
            await SupportExpandedSection.FadeTo(0, 180, Easing.CubicIn);
            SupportExpandedSection.IsVisible = false;
            IsSupportExpanded = false;
        }

        _supportAnimating = false;
    }

    private void OnSupportMessageChanged(object sender, TextChangedEventArgs e)
    {
        var length = e.NewTextValue?.Length ?? 0;
        CharCountLabel.Text = $"{length} / 100";
        CharCountLabel.TextColor = length >= 90
            ? Color.FromArgb("#a855f7")
            : Color.FromArgb("#4a3a6a");
    }

    private async void OnAttachScreenshotClicked(object sender, EventArgs e)
    {
        try
        {
            var action = await this.ShowStyledActionSheetAsync(_loc["Profile_AttachScreenshot"], _loc["Alert_Cancel"], _loc["Scan_TakePhoto"], _loc["Scan_ChooseGallery"]);

            FileResult? photo = null;
            if (action == _loc["Scan_TakePhoto"])
            {
                if (MediaPicker.Default.IsCaptureSupported)
                    photo = await MediaPicker.Default.CapturePhotoAsync();
                else
                    await this.ShowStyledAlertAsync("Not Supported", "Camera is not available on this device.", "OK");
            }
            else if (action == _loc["Scan_ChooseGallery"])
            {
                photo = await MediaPicker.Default.PickPhotoAsync();
            }

            if (photo == null) return;

            // Validate file size (5 MB)
            var stream = await photo.OpenReadAsync();
            if (stream.Length > 5 * 1024 * 1024)
            {
                stream.Dispose();
                await this.ShowStyledAlertAsync("Too Large", "Screenshot must be under 5 MB.", "OK");
                return;
            }

            // Dispose previous stream if any
            _screenshotStream?.Dispose();

            _screenshotStream = stream;
            _screenshotFileName = photo.FileName;

            // Update UI
            ScreenshotFileNameLabel.Text = photo.FileName;
            ScreenshotInfoRow.IsVisible = true;
            RemoveScreenshotButton.IsVisible = true;

            // Show preview
            ScreenshotPreviewBorder.IsVisible = true;
            ScreenshotPreview.Source = ImageSource.FromStream(() =>
            {
                var previewStream = new MemoryStream();
                _screenshotStream.Position = 0;
                _screenshotStream.CopyTo(previewStream);
                previewStream.Position = 0;
                return previewStream;
            });

            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Screenshot attached: {photo.FileName} ({stream.Length} bytes)");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Screenshot attach error: {ex.Message}");
        }
    }

    private void OnRemoveScreenshotClicked(object sender, EventArgs e)
    {
        _screenshotStream?.Dispose();
        _screenshotStream = null;
        _screenshotFileName = null;

        ScreenshotFileNameLabel.Text = string.Empty;
        ScreenshotInfoRow.IsVisible = false;
        RemoveScreenshotButton.IsVisible = false;
        ScreenshotPreviewBorder.IsVisible = false;
        ScreenshotPreview.Source = null;
    }

    private void ClearScreenshotState()
    {
        _screenshotStream?.Dispose();
        _screenshotStream = null;
        _screenshotFileName = null;
        ScreenshotFileNameLabel.Text = string.Empty;
        ScreenshotInfoRow.IsVisible = false;
        RemoveScreenshotButton.IsVisible = false;
        ScreenshotPreviewBorder.IsVisible = false;
        ScreenshotPreview.Source = null;
    }

    private async void OnSendSupportTicketClicked(object sender, EventArgs e)
    {
        var message = SupportMessageEditor.Text?.Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            await SupportMessageEditor.TranslateTo(-8, 0, 60);
            await SupportMessageEditor.TranslateTo(8, 0, 60);
            await SupportMessageEditor.TranslateTo(-4, 0, 50);
            await SupportMessageEditor.TranslateTo(0, 0, 50);
            await this.ShowStyledAlertAsync("Empty Message", "Please write something before submitting.", "OK");
            return;
        }

        // Button press animation
        await SendTicketButton.ScaleTo(0.95, 80);
        await SendTicketButton.ScaleTo(1.0, 80);

        try
        {
            // Prepare screenshot stream for upload (rewind if present)
            Stream? uploadStream = null;
            if (_screenshotStream != null)
            {
                _screenshotStream.Position = 0;
                uploadStream = _screenshotStream;
            }

            var request = new SupportTicketApiClient.SubmitTicketRequest
            {
                Message = message,
                AppVersion = AppVersion,
                Platform = $"{DeviceInfo.Platform} {DeviceInfo.VersionString}",
                ScreenshotStream = uploadStream,
                ScreenshotFileName = _screenshotFileName
            };

            var (ticketId, remainingSeconds, error) = await _supportTicketApiClient.SubmitTicketAsync(request);

            if (ticketId.HasValue)
            {
                SupportMessageEditor.Text = string.Empty;
                ClearScreenshotState();
                // Collapse the card
                await SupportExpandedSection.FadeTo(0, 180, Easing.CubicIn);
                SupportExpandedSection.IsVisible = false;
                IsSupportExpanded = false;
                await this.ShowStyledAlertAsync("Ticket Submitted",
                    "Thank you! Your support ticket has been received. We'll get back to you soon.",
                    "OK");
            }
            else if (error == "rate_limited")
            {
                var minutes = remainingSeconds / 60;
                var seconds = remainingSeconds % 60;
                var waitMsg = minutes > 0
                    ? $"{minutes}m {seconds}s"
                    : $"{seconds} second{(seconds != 1 ? "s" : "")}";
                await this.ShowStyledAlertAsync("Please Wait",
                    $"You already submitted a ticket recently.\nYou can send another in {waitMsg}.",
                    "OK");
            }
            else
            {
                await this.ShowStyledAlertAsync("Error",
                    "Failed to submit your ticket. Please try again later.",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Support ticket error: {ex.Message}");
            await this.ShowStyledAlertAsync("Oops", "Something went wrong. Please try again later.", "OK");
        }
    }

    private async void OnAboutClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AboutUsPage());
    }

    private async void OnTermsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new TermsOfServicePage());
    }

    private async void OnPrivacyClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PrivacyPolicyPage());
    }

    #endregion

    #region Authentication

    private TaskCompletionSource<bool>? _signOutTcs;

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
#if ANDROID
        var confirm = await ShowSignOutOverlayAsync();
#else
        var confirm = await DisplayAlert(_loc["Profile_SignOut"], _loc["Profile_SignOutConfirm"], _loc["Profile_SignOut"], _loc["Alert_Cancel"]);
#endif

        if (confirm)
        {
            await _authService.SignOutAsync();
            Application.Current!.MainPage = new Views.Auth.LoginPage();
        }
    }

    private async Task<bool> ShowSignOutOverlayAsync()
    {
        _signOutTcs = new TaskCompletionSource<bool>();

        SignOutOverlay.IsVisible = true;
        SignOutOverlay.Opacity = 0;
        SignOutDialogBorder.Opacity = 0;
        SignOutDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            SignOutOverlay.FadeTo(1, 200, Easing.CubicOut),
            SignOutDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            SignOutDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );

        return await _signOutTcs.Task;
    }

    private async Task HideSignOutOverlayAsync()
    {
        await Task.WhenAll(
            SignOutDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            SignOutDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await SignOutOverlay.FadeTo(0, 150, Easing.CubicIn);
        SignOutOverlay.IsVisible = false;
    }

    private async void OnSignOutOverlayConfirmClicked(object sender, EventArgs e)
    {
        await HideSignOutOverlayAsync();
        _signOutTcs?.TrySetResult(true);
    }

    private async void OnSignOutOverlayCancelClicked(object sender, EventArgs e)
    {
        await HideSignOutOverlayAsync();
        _signOutTcs?.TrySetResult(false);
    }

    #endregion

    #region Subscription Overlay (Android)

    private async Task ShowSubscriptionOverlayAsync()
    {
        SubscriptionUpgradeButton.IsVisible = !IsPremium;

        // Re-assign text so iOS re-measures labels that were skipped while overlay was hidden
        SubOverlayCancelLabel.Text = _loc["Alert_Cancel"];
        SubOverlayViewPlanLabel.Text = _loc["Sub_ViewPlanDetails"];
        SubOverlayUpgradeLabel.Text = _loc["Profile_UpgradeToPremium"];
        SubOverlayRemoveLabel.Text = _loc["Sub_RemoveSub"];

        SubscriptionOverlay.IsVisible = true;
        SubscriptionOverlay.Opacity = 0;
        SubscriptionDialogBorder.Opacity = 0;
        SubscriptionDialogBorder.Scale = 0.88;

        await Task.WhenAll(
            SubscriptionOverlay.FadeTo(1, 200, Easing.CubicOut),
            SubscriptionDialogBorder.FadeTo(1, 260, Easing.CubicIn),
            SubscriptionDialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );
    }

    private async Task HideSubscriptionOverlayAsync()
    {
        await Task.WhenAll(
            SubscriptionDialogBorder.FadeTo(0, 220, Easing.CubicIn),
            SubscriptionDialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
        );
        await SubscriptionOverlay.FadeTo(0, 150, Easing.CubicIn);
        SubscriptionOverlay.IsVisible = false;
    }

    private async void OnSubscriptionOverlayViewPlanClicked(object sender, EventArgs e)
    {
        await HideSubscriptionOverlayAsync();
        await ShowPlanDetails();
    }

    private async void OnSubscriptionOverlayUpgradeClicked(object sender, EventArgs e)
    {
        await HideSubscriptionOverlayAsync();
        await Navigation.PushAsync(new PremiumComparisonPage());
    }

    private async void OnSubscriptionOverlayRemoveClicked(object sender, EventArgs e)
    {
        await HideSubscriptionOverlayAsync();
        await RemoveSubscriptionAsync();
    }

    private async void OnSubscriptionOverlayCancelClicked(object sender, EventArgs e)
    {
        await HideSubscriptionOverlayAsync();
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
