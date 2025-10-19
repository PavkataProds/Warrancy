using System.ComponentModel;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class ProfileMenuPage : ContentPage, INotifyPropertyChanged
{
    private readonly AuthenticationService _authService;
    private string _userName = "John Doe";
    private string _userEmail = "john.doe@example.com";
    private string _appVersion = "1.0.0";
    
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

    public ProfileMenuPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        BindingContext = this;
        LoadUserProfile();
    }

    private async void LoadUserProfile()
    {
        try
        {
            // Load from authentication service
            var userName = await _authService.GetUserNameAsync();
            var userEmail = await _authService.GetUserEmailAsync();
            
            if (!string.IsNullOrEmpty(userName))
            {
                UserName = userName;
            }
            
            if (!string.IsNullOrEmpty(userEmail))
            {
                UserEmail = userEmail;
            }
            
            AppVersion = "1.0.0";
            
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Loaded user profile: {UserName} ({UserEmail})");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error loading user profile: {ex.Message}");
        }
    }

    #region Profile Actions
    
    private async void OnEditProfileClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Edit Profile clicked");
            
            var action = await DisplayActionSheet(
                "Edit Profile Options", 
                "Cancel", 
                null,
                "Change Name",
                "Change Email", 
                "Change Profile Photo",
                "Update Bio"
            );

            switch (action)
            {
                case "Change Name":
                    var newName = await DisplayPromptAsync("Change Name", "Enter your new name:", "Save", "Cancel", UserName);
                    if (!string.IsNullOrWhiteSpace(newName))
                    {
                        UserName = newName;
                        await DisplayAlert("Success", "Name updated successfully!", "OK");
                    }
                    break;
                    
                case "Change Email":
                    var newEmail = await DisplayPromptAsync("Change Email", "Enter your new email:", "Save", "Cancel", UserEmail, keyboard: Keyboard.Email);
                    if (!string.IsNullOrWhiteSpace(newEmail) && newEmail.Contains("@"))
                    {
                        UserEmail = newEmail;
                        await DisplayAlert("Success", "Email updated successfully!", "OK");
                    }
                    else if (!string.IsNullOrWhiteSpace(newEmail))
                    {
                        await DisplayAlert("Error", "Please enter a valid email address.", "OK");
                    }
                    break;
                    
                case "Change Profile Photo":
                    await DisplayAlert("Profile Photo", "Profile photo change functionality coming soon!", "OK");
                    break;
                    
                case "Update Bio":
                    await DisplayAlert("Bio", "Bio update functionality coming soon!", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnEditProfileClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while editing profile.", "OK");
        }
    }

    #endregion

    #region Account Management

    private async void OnAccountSettingsClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Account Settings clicked");
            
            var action = await DisplayActionSheet(
                "Account Settings", 
                "Cancel", 
                null,
                "Privacy Settings",
                "Data & Storage", 
                "Linked Accounts",
                "Subscription"
            );

            switch (action)
            {
                case "Privacy Settings":
                    await DisplayAlert("Privacy Settings", "Privacy settings functionality coming soon!", "OK");
                    break;
                case "Data & Storage":
                    OnStorageClicked(sender, e);
                    break;
                case "Linked Accounts":
                    await DisplayAlert("Linked Accounts", "Manage linked social media and cloud accounts functionality coming soon!", "OK");
                    break;
                case "Subscription":
                    await DisplayAlert("Subscription", "Premium subscription management coming soon!", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnAccountSettingsClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while accessing account settings.", "OK");
        }
    }

    private async void OnSecurityClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Security clicked");
            
            var action = await DisplayActionSheet(
                "Security Settings", 
                "Cancel", 
                null,
                "Change Password",
                "Two-Factor Authentication", 
                "Login History",
                "App Permissions"
            );

            switch (action)
            {
                case "Change Password":
                    await DisplayAlert("Change Password", "Password change functionality coming soon!\n\nFor security, this will be handled through a secure authentication flow.", "OK");
                    break;
                case "Two-Factor Authentication":
                    await DisplayAlert("Two-Factor Auth", "2FA setup functionality coming soon!\n\nThis will include SMS, Authenticator app, and backup codes.", "OK");
                    break;
                case "Login History":
                    await DisplayAlert("Login History", "Login history tracking functionality coming soon!", "OK");
                    break;
                case "App Permissions":
                    await DisplayAlert("App Permissions", "App permission management functionality coming soon!", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnSecurityClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while accessing security settings.", "OK");
        }
    }

    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Notifications clicked");
            
            // Show comprehensive notification settings
            string settingsMessage = @"Notification Settings

Configure how and when you receive notifications:

?? Push Notifications: Enabled
?? Email Notifications: Enabled
?? Warranty Alerts: Enabled
?? SMS Alerts: Disabled
?? Sound: Enabled
?? Vibration: Enabled

What would you like to configure?";
            
            var action = await DisplayActionSheet(
                settingsMessage, 
                "Cancel", 
                null,
                "Push Notification Settings",
                "Email Notification Settings", 
                "Warranty Expiration Alerts",
                "Document Update Alerts",
                "System Notifications",
                "SMS Alerts (Premium)",
                "Notification Sound & Vibration",
                "Quiet Hours",
                "Reset to Defaults"
            );

            switch (action)
            {
                case "Push Notification Settings":
                    bool pushEnabled = await DisplayAlert(
                        "Push Notifications", 
                        "Push notifications allow you to receive real-time updates about your warranties and documents.\n\nCurrent Status: Enabled\n\nWould you like to disable push notifications?", 
                        "Disable", 
                        "Keep Enabled"
                    );
                    if (pushEnabled)
                    {
                        await DisplayAlert("Disabled", "Push notifications have been disabled. You can re-enable them anytime.", "OK");
                    }
                    break;
                    
                case "Email Notification Settings":
                    var emailFrequency = await DisplayActionSheet(
                        "Email Notifications", 
                        "Cancel", 
                        null,
                        "Real-time (Immediate)",
                        "Daily Digest", 
                        "Weekly Summary",
                        "Turn Off Email Notifications"
                    );
                    if (!string.IsNullOrEmpty(emailFrequency) && emailFrequency != "Cancel")
                    {
                        await DisplayAlert("Updated", $"Email notifications set to: {emailFrequency}", "OK");
                    }
                    break;
                    
                case "Warranty Expiration Alerts":
                    var warrantyTiming = await DisplayActionSheet(
                        "Warranty Alerts", 
                        "Cancel", 
                        null,
                        "30 days before expiration",
                        "14 days before expiration", 
                        "7 days before expiration",
                        "1 day before expiration",
                        "Multiple reminders"
                    );
                    if (!string.IsNullOrEmpty(warrantyTiming) && warrantyTiming != "Cancel")
                    {
                        await DisplayAlert("Updated", $"Warranty alerts will be sent: {warrantyTiming}", "OK");
                    }
                    break;
                    
                case "Document Update Alerts":
                    bool docAlerts = await DisplayAlert(
                        "Document Updates", 
                        "Receive notifications when:\n• Documents are uploaded\n• Documents are modified\n• Documents are shared with you\n• Cloud sync completes\n\nCurrent Status: Enabled\n\nDisable document update alerts?", 
                        "Disable", 
                        "Keep Enabled"
                    );
                    if (docAlerts)
                    {
                        await DisplayAlert("Disabled", "Document update alerts have been disabled.", "OK");
                    }
                    break;
                    
                case "System Notifications":
                    bool sysNotif = await DisplayAlert(
                        "System Notifications", 
                        "System notifications include:\n• App updates available\n• Security alerts\n• Account changes\n• New features\n\nCurrent Status: Enabled\n\nDisable system notifications?", 
                        "Disable", 
                        "Keep Enabled"
                    );
                    if (sysNotif)
                    {
                        await DisplayAlert("Disabled", "System notifications have been disabled.", "OK");
                    }
                    break;
                    
                case "SMS Alerts (Premium)":
                    await DisplayAlert(
                        "SMS Alerts", 
                        "SMS alerts are a premium feature!\n\nGet text message notifications for:\n• Critical warranty expirations\n• Important document updates\n• Security alerts\n\nUpgrade to Premium to enable SMS alerts.", 
                        "Learn More", 
                        "Cancel"
                    );
                    break;
                    
                case "Notification Sound & Vibration":
                    var soundOption = await DisplayActionSheet(
                        "Sound & Vibration", 
                        "Cancel", 
                        null,
                        "Sound: On, Vibration: On",
                        "Sound: On, Vibration: Off", 
                        "Sound: Off, Vibration: On",
                        "Sound: Off, Vibration: Off",
                        "Choose Custom Sound"
                    );
                    if (!string.IsNullOrEmpty(soundOption) && soundOption != "Cancel")
                    {
                        if (soundOption == "Choose Custom Sound")
                        {
                            await DisplayAlert("Custom Sound", "Custom notification sounds functionality coming soon!", "OK");
                        }
                        else
                        {
                            await DisplayAlert("Updated", $"Notification settings: {soundOption}", "OK");
                        }
                    }
                    break;
                    
                case "Quiet Hours":
                    var quietHours = await DisplayActionSheet(
                        "Quiet Hours", 
                        "Cancel", 
                        null,
                        "Enable Quiet Hours (10 PM - 8 AM)",
                        "Custom Time Range", 
                        "Weekends Only",
                        "Disable Quiet Hours"
                    );
                    if (!string.IsNullOrEmpty(quietHours) && quietHours != "Cancel")
                    {
                        if (quietHours == "Custom Time Range")
                        {
                            await DisplayAlert("Custom Range", "Custom quiet hours functionality coming soon!\n\nYou'll be able to set specific times when notifications are silenced.", "OK");
                        }
                        else
                        {
                            await DisplayAlert("Updated", $"Quiet hours: {quietHours}", "OK");
                        }
                    }
                    break;
                    
                case "Reset to Defaults":
                    bool resetConfirm = await DisplayAlert(
                        "Reset Settings", 
                        "This will reset all notification settings to their default values.\n\nAre you sure?", 
                        "Reset", 
                        "Cancel"
                    );
                    if (resetConfirm)
                    {
                        await DisplayAlert("Reset Complete", "All notification settings have been reset to defaults.", "OK");
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnNotificationsClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while accessing notification settings.", "OK");
        }
    }

    #endregion

    #region App Settings

    private async void OnThemeClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Theme clicked");
            
            var currentTheme = Application.Current?.UserAppTheme ?? AppTheme.Dark;
            var themeText = currentTheme == AppTheme.Dark ? "Dark" : "Light";
            
            var action = await DisplayActionSheet(
                $"Theme Settings (Current: {themeText})", 
                "Cancel", 
                null,
                "Light Theme",
                "Dark Theme", 
                "System Default"
            );

            switch (action)
            {
                case "Light Theme":
                    if (Application.Current != null)
                    {
                        Application.Current.UserAppTheme = AppTheme.Light;
                        await DisplayAlert("Theme Changed", "Switched to Light theme!", "OK");
                    }
                    break;
                case "Dark Theme":
                    if (Application.Current != null)
                    {
                        Application.Current.UserAppTheme = AppTheme.Dark;
                        await DisplayAlert("Theme Changed", "Switched to Dark theme!", "OK");
                    }
                    break;
                case "System Default":
                    if (Application.Current != null)
                    {
                        Application.Current.UserAppTheme = AppTheme.Unspecified;
                        await DisplayAlert("Theme Changed", "Now following system theme!", "OK");
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnThemeClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while changing theme.", "OK");
        }
    }

    private async void OnLanguageClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Language clicked");
            
            var currentCulture = System.Globalization.CultureInfo.CurrentCulture.DisplayName;
            
            var action = await DisplayActionSheet(
                $"Language Settings (Current: {currentCulture})", 
                "Cancel", 
                null,
                "English",
                "Spanish", 
                "French",
                "German",
                "System Default"
            );

            switch (action)
            {
                case "English":
                    await DisplayAlert("Language", "English language support coming soon!", "OK");
                    break;
                case "Spanish":
                    await DisplayAlert("Idioma", "Spanish language support coming soon!", "OK");
                    break;
                case "French":
                    await DisplayAlert("Langue", "French language support coming soon!", "OK");
                    break;
                case "German":
                    await DisplayAlert("Sprache", "German language support coming soon!", "OK");
                    break;
                case "System Default":
                    await DisplayAlert("Language", "System language detection functionality coming soon!", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnLanguageClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while changing language.", "OK");
        }
    }

    private async void OnStorageClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Storage clicked");
            
            var action = await DisplayActionSheet(
                "Storage Management", 
                "Cancel", 
                null,
                "Clear Cache",
                "Export Data", 
                "Import Data",
                "Storage Info"
            );

            switch (action)
            {
                case "Clear Cache":
                    var confirmClear = await DisplayAlert("Clear Cache", "This will clear cached files.\n\nContinue?", "Yes", "No");
                    if (confirmClear)
                    {
                        await DisplayAlert("Cache Cleared", "Cache has been cleared successfully!", "OK");
                    }
                    break;
                case "Export Data":
                    await DisplayAlert("Export Data", "Data export functionality coming soon!\n\nYou'll be able to export your warranties and documents.", "OK");
                    break;
                case "Import Data":
                    await DisplayAlert("Import Data", "Data import functionality coming soon!", "OK");
                    break;
                case "Storage Info":
                    await DisplayAlert("Storage Info", "Storage analytics functionality coming soon!\n\nYou'll see detailed storage usage information.", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnStorageClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while accessing storage settings.", "OK");
        }
    }

    #endregion

    #region Support

    private async void OnHelpClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Help clicked");
            
            var action = await DisplayActionSheet(
                "Help Center", 
                "Cancel", 
                null,
                "Frequently Asked Questions",
                "User Guide", 
                "Video Tutorials",
                "Report a Bug"
            );

            switch (action)
            {
                case "Frequently Asked Questions":
                    await DisplayAlert("FAQ", "Frequently Asked Questions functionality coming soon!\n\nWe'll have comprehensive FAQs covering all app features.", "OK");
                    break;
                case "User Guide":
                    await DisplayAlert("User Guide", "Interactive user guide functionality coming soon!", "OK");
                    break;
                case "Video Tutorials":
                    await DisplayAlert("Tutorials", "Video tutorial library functionality coming soon!", "OK");
                    break;
                case "Report a Bug":
                    await DisplayAlert("Report Bug", "Bug reporting functionality coming soon!\n\nFor now, please contact support directly.", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnHelpClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while accessing help.", "OK");
        }
    }

    private async void OnContactClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Contact clicked");
            
            var action = await DisplayActionSheet(
                "Contact Us", 
                "Cancel", 
                null,
                "Send Email",
                "Live Chat", 
                "Phone Support",
                "Social Media"
            );

            switch (action)
            {
                case "Send Email":
                    await DisplayAlert("Email Support", "Email support functionality coming soon!\n\nFor now, please email us at: support@warrancy.com", "OK");
                    break;
                case "Live Chat":
                    await DisplayAlert("Live Chat", "Live chat functionality coming soon!", "OK");
                    break;
                case "Phone Support":
                    await DisplayAlert("Phone Support", "Phone support functionality coming soon!\n\nSupport Hours: Mon-Fri 9AM-5PM PST", "OK");
                    break;
                case "Social Media":
                    await DisplayAlert("Social Media", "Follow us on social media for updates and support!", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnContactClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred while contacting support.", "OK");
        }
    }

    private async void OnAboutClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] About clicked");
            
            await DisplayAlert(
                "About Warrancy", 
                $"Version {AppVersion}\nWarranty Management App\n\n© 2024 Warrancy. All rights reserved.\n\nBuilt with .NET MAUI for cross-platform excellence.",
                "OK"
            );
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnAboutClicked: {ex.Message}");
            await DisplayAlert("About", $"Version {AppVersion}\nWarranty Management App\n\n© 2024 Warrancy. All rights reserved.", "OK");
        }
    }

    #endregion

    #region Authentication

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Sign Out clicked");
            
            bool result = await DisplayAlert(
                "Sign Out", 
                "Are you sure you want to sign out?\n\nYou'll need to sign in again to access your data.", 
                "Sign Out", 
                "Cancel"
            );
            
            if (result)
            {
                try
                {
                    System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Clearing authentication...");
                    
                    // Clear authentication data
                    await _authService.ClearAuthenticationAsync();
                    
                    System.Diagnostics.Debug.WriteLine("[ProfileMenuPage] Authentication cleared, navigating to login...");
                    
                    // Navigate to login page
                    Application.Current!.MainPage = new Views.Auth.LoginPage();
                }
                catch (Exception signOutEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Sign out error: {signOutEx.Message}");
                    await DisplayAlert("Error", "An error occurred during sign out. Please try again.", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileMenuPage] Error in OnSignOutClicked: {ex.Message}");
            await DisplayAlert("Error", "An error occurred. Please try again.", "OK");
        }
    }

    #endregion

    #region Legacy Event Handlers (for compatibility)

    private void OnAccountClicked(object sender, EventArgs e)
    {
        OnAccountSettingsClicked(sender, e);
    }

    private void OnAboutUsClicked(object sender, EventArgs e)
    {
        OnAboutClicked(sender, e);
    }

    private void OnAppearanceClicked(object sender, EventArgs e)
    {
        OnThemeClicked(sender, e);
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