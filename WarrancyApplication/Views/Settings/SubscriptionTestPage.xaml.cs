using System;
using System.Diagnostics;
using Microsoft.Maui.Controls;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class SubscriptionTestPage : ContentPage
{
    public SubscriptionTestPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadSubscriptionStatusAsync();
    }

    private async Task LoadSubscriptionStatusAsync()
    {
        try
        {
            Debug.WriteLine("[SubscriptionTest] Loading subscription status...");
            
            var authService = AuthenticationService.Instance;
            var userEmail = await authService.GetUserEmailAsync();
            
            if (string.IsNullOrEmpty(userEmail))
            {
                await DisplayAlert("Error", "User not authenticated", "OK");
                return;
            }

            // Call the subscription status API
            var apiClient = new SubscriptionApiClient();
            var status = await apiClient.GetSubscriptionStatusAsync();

            if (status != null)
            {
                UpdateUI(status);
                Debug.WriteLine($"[SubscriptionTest] Loaded status: {status.SubscriptionTier}");
            }
            else
            {
                TierLabel.Text = "Error loading";
                StatusLabel.Text = "Error";
                StatusLabel.TextColor = Colors.Red;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SubscriptionTest] Error loading status: {ex.Message}");
            await DisplayAlert("Error", $"Failed to load subscription status: {ex.Message}", "OK");
        }
    }

    private void UpdateUI(SubscriptionStatus status)
    {
        // Tier
        TierLabel.Text = status.SubscriptionTier;
        TierLabel.TextColor = status.SubscriptionTier == "Free" 
            ? Color.FromArgb("#94a3b8") 
            : Color.FromArgb("#10b981");

        // Status
        StatusLabel.Text = status.IsActive ? "? Active" : "? Inactive";
        StatusLabel.TextColor = status.IsActive 
            ? Color.FromArgb("#10b981") 
            : Color.FromArgb("#ef4444");

        // Expires
        if (status.ExpiresAt.HasValue)
        {
            var daysRemaining = (status.ExpiresAt.Value - DateTime.UtcNow).Days;
            ExpiresLabel.Text = $"{status.ExpiresAt.Value:MMM dd, yyyy} ({daysRemaining} days)";
            ExpiresLabel.TextColor = daysRemaining < 7 
                ? Color.FromArgb("#f59e0b") 
                : Color.FromArgb("#a0aec0");
        }
        else
        {
            ExpiresLabel.Text = status.SubscriptionTier == "Free" ? "N/A" : "Never";
            ExpiresLabel.TextColor = Color.FromArgb("#a0aec0");
        }

        // Custom Templates
        CustomTemplatesLabel.Text = status.Features.CanUseCustomTemplates ? "? Enabled" : "?? Locked";
        CustomTemplatesLabel.TextColor = status.Features.CanUseCustomTemplates 
            ? Color.FromArgb("#10b981") 
            : Color.FromArgb("#ef4444");

        // Document Limit
        var limit = status.Features.DocumentLimit == -1 ? "Unlimited" : status.Features.DocumentLimit.ToString();
        DocumentLimitLabel.Text = $"{status.Features.CurrentDocumentCount} / {limit}";
        DocumentLimitLabel.TextColor = Color.FromArgb("#a0aec0");
    }

    private async void OnGrantProClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Grant PRO Subscription",
                "This will upgrade your account to PRO for 1 month (for testing only).",
                "Grant PRO",
                "Cancel");

            if (!confirm) return;

            Debug.WriteLine("[SubscriptionTest] Granting PRO subscription...");

            var authService = AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "User not authenticated", "OK");
                return;
            }

            // Get the user's stored email from the backend (not from MSAL token)
            var userClient = new UserApiClient();
            var userInfo = await userClient.GetUserByIdAsync(userId.Value);
            
            if (userInfo == null)
            {
                await DisplayAlert("Error", "Could not retrieve user information", "OK");
                return;
            }

            Debug.WriteLine($"[SubscriptionTest] Using backend email: {userInfo.Email}");

            var apiClient = new SubscriptionApiClient();
            var expiresAt = DateTime.UtcNow.AddMonths(1);
            
            var success = await apiClient.UpdateSubscriptionAsync(
                userInfo.Email, // Use email from backend, not from MSAL
                "Premium",
                expiresAt);

            if (success)
            {
                await DisplayAlert(
                    "Success! ?", 
                    $"PRO subscription granted until {expiresAt:MMM dd, yyyy}!\n\nYou can now access custom templates and premium features.", 
                    "Awesome!");
                
                await LoadSubscriptionStatusAsync();
            }
            else
            {
                await DisplayAlert("Error", "Failed to grant PRO subscription", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SubscriptionTest] Error granting PRO: {ex.Message}");
            await DisplayAlert("Error", $"Failed to grant PRO: {ex.Message}", "OK");
        }
    }

    private async void OnRemoveSubscriptionClicked(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Remove Subscription",
                "This will downgrade your account to Free tier. Are you sure?",
                "Remove",
                "Cancel");

            if (!confirm) return;

            Debug.WriteLine("[SubscriptionTest] Removing subscription...");

            var authService = AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "User not authenticated", "OK");
                return;
            }

            // Get the user's stored email from the backend (not from MSAL token)
            var userClient = new UserApiClient();
            var userInfo = await userClient.GetUserByIdAsync(userId.Value);
            
            if (userInfo == null)
            {
                await DisplayAlert("Error", "Could not retrieve user information", "OK");
                return;
            }

            Debug.WriteLine($"[SubscriptionTest] Using backend email: {userInfo.Email}");

            var apiClient = new SubscriptionApiClient();
            
            var success = await apiClient.UpdateSubscriptionAsync(
                userInfo.Email, // Use email from backend, not from MSAL
                "Free",
                null);

            if (success)
            {
                await DisplayAlert(
                    "Subscription Removed", 
                    "Your account has been downgraded to Free tier.\n\nPremium features are now locked.", 
                    "OK");
                
                await LoadSubscriptionStatusAsync();
            }
            else
            {
                await DisplayAlert("Error", "Failed to remove subscription", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SubscriptionTest] Error removing subscription: {ex.Message}");
            await DisplayAlert("Error", $"Failed to remove subscription: {ex.Message}", "OK");
        }
    }

    private async void OnTestCustomTemplatesClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new Views.Templates.TemplateListPage());
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadSubscriptionStatusAsync();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
