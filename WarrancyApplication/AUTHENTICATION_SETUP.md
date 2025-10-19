# Authentication & Login Page

## Overview
The Warrancy application now includes a beautiful, modern login page with support for Google and Facebook authentication through Azure AD B2C. The app checks authentication status on startup and shows the login page only when needed.

## Features

### ?? Modern UI Design
- **Liquid Glass Aesthetic**: Semi-transparent backgrounds with subtle gradients
- **Brand Identity**: App logo and tagline prominently displayed
- **Social Login Buttons**: Styled Google and Facebook sign-in buttons with proper branding
- **Optional Email Login**: Placeholder for future email/password authentication
- **Loading States**: Activity indicator during authentication process
- **Legal Links**: Terms of Service and Privacy Policy links

### ?? Authentication Flow
1. **App Startup**: Checks for existing authentication
2. **Loading Screen**: Shows app logo while checking auth state
3. **Conditional Navigation**:
   - ? **Authenticated**: Goes directly to main app (HomePage)
   - ? **Not Authenticated**: Shows LoginPage
4. **Post-Login**: Navigates to main app after successful authentication
5. **Logout**: Clears auth data and returns to LoginPage

### ?? Secure Storage
Authentication data is stored securely using `SecureStorage` API:
- Auth token
- User ID
- User name
- User email
- Auth provider (Google/Facebook)
- Authentication status

## Files Created

### 1. `Services/AuthenticationService.cs`
Singleton service for managing authentication state:

```csharp
// Check if user is logged in
await AuthenticationService.Instance.IsAuthenticatedAsync();

// Get user information
var userId = await AuthenticationService.Instance.GetUserIdAsync();
var userName = await AuthenticationService.Instance.GetUserNameAsync();
var userEmail = await AuthenticationService.Instance.GetUserEmailAsync();
var provider = await AuthenticationService.Instance.GetAuthProviderAsync();

// Save authentication after login
await AuthenticationService.Instance.SaveAuthenticationAsync(
    token, userId, userName, userEmail, provider
);

// Logout
await AuthenticationService.Instance.ClearAuthenticationAsync();
```

### 2. `Views/Auth/LoginPage.xaml`
Beautiful login UI with:
- App logo and branding
- Welcome message
- Google sign-in button (white with Google branding)
- Facebook sign-in button (Facebook blue)
- Email sign-in option (coming soon)
- Terms of Service and Privacy Policy links

### 3. `Views/Auth/LoginPage.xaml.cs`
Login page logic with:
- Provider-specific authentication handlers
- Demo login mode for testing
- Azure AD B2C integration placeholder
- Error handling and loading states

## Updates to Existing Files

### `App.xaml.cs`
- Removed automatic warranty loading on app start
- Added authentication check on startup
- Shows loading screen while checking auth state
- Navigates to LoginPage or AppShell based on auth status

### `Views/Main/HomePage.xaml.cs`
- Integrated with `AuthenticationService`
- Loads authenticated user's ID
- Personalizes greeting with user's first name
- Updates greeting on refresh

### `Views/Settings/ProfileMenuPage.xaml.cs`
- Integrated with `AuthenticationService`
- Displays authenticated user's name and email
- Implements proper logout functionality
- Clears auth data and navigates to LoginPage

## Azure AD B2C Integration (To Be Implemented)

### Prerequisites
1. **Azure AD B2C Tenant**: Create a B2C tenant in Azure Portal
2. **App Registration**: Register your MAUI app in Azure AD B2C
3. **Identity Providers**: Configure Google and Facebook as identity providers
4. **User Flows**: Set up sign-in user flow

### NuGet Package Required
```xml
<PackageReference Include="Microsoft.Identity.Client" Version="4.61.0" />
```

### Implementation Steps

#### 1. Configure Azure AD B2C
```csharp
// Add to MauiProgram.cs
public static MauiApp CreateMauiApp()
{
    var builder = MauiApp.CreateBuilder();
    
    // Configure MSAL
    builder.Services.AddSingleton<IPublicClientApplication>(sp =>
    {
        var app = PublicClientApplicationBuilder
            .Create(ClientId)
            .WithB2CAuthority(Authority)
            .WithRedirectUri(RedirectUri)
            .Build();
        return app;
    });
    
    // ... rest of configuration
}
```

#### 2. Update LoginPage.xaml.cs
Replace the demo login with actual Azure AD B2C authentication:

```csharp
private async Task SignInWithProvider(string provider)
{
    try
    {
        LoadingIndicator.IsVisible = true;
        LoadingIndicator.IsRunning = true;

        // Get MSAL client
        var msalClient = Application.Current.Handler.MauiContext.Services
            .GetService<IPublicClientApplication>();

        // Define scopes
        var scopes = new[] { "openid", "profile", "email" };

        // Authenticate with Azure AD B2C
        var result = await msalClient
            .AcquireTokenInteractive(scopes)
            .WithPrompt(Prompt.SelectAccount)
            .ExecuteAsync();

        if (result != null)
        {
            // Extract user information
            var userId = Guid.Parse(result.UniqueId);
            var userName = result.Account.Username;
            var userEmail = result.ClaimsPrincipal.FindFirst("emails")?.Value 
                ?? result.Account.Username;

            // Save authentication
            await _authService.SaveAuthenticationAsync(
                result.AccessToken,
                userId,
                userName,
                userEmail,
                provider
            );

            // Navigate to main app
            Application.Current!.MainPage = new AppShell();
        }
    }
    catch (MsalException ex)
    {
        Debug.WriteLine($"[LoginPage] MSAL error: {ex.Message}");
        await DisplayAlert("Authentication Error", 
            "Failed to sign in. Please try again.", "OK");
    }
    finally
    {
        LoadingIndicator.IsVisible = false;
        LoadingIndicator.IsRunning = false;
    }
}
```

#### 3. Configure App Settings
Add configuration to `appsettings.json` or use constants:

```csharp
public static class AzureAdB2CConfig
{
    public const string TenantName = "your-tenant";
    public const string TenantId = "your-tenant-id";
    public const string ClientId = "your-client-id";
    public const string PolicySignIn = "B2C_1_signin";
    
    public static string Authority => 
        $"https://{TenantName}.b2clogin.com/tfp/{TenantName}.onmicrosoft.com/{PolicySignIn}";
    
    public static string RedirectUri => 
        DeviceInfo.Platform == DevicePlatform.Android 
            ? "msauth://com.warrancy.app/callback"
            : "msauth.com.warrancy.app://auth";
}
```

## Demo Mode (Current Implementation)

For testing purposes, the app includes a demo login mode:

### How to Use Demo Mode
1. Launch the app
2. Click "Continue with Google" or "Continue with Facebook"
3. Click "Yes" when asked to use demo login
4. App will simulate authentication and log you in

### Demo Credentials
- **User ID**: 789e4567-e89b-12d3-a456-426614174000
- **User Name**: John Doe
- **Email**: john.doe@gmail.com (Google) or john.doe@facebook.com (Facebook)

**?? Important**: Remove demo login before production deployment!

## Testing Authentication Flow

### Test Login
1. Clear app data (if previously logged in)
2. Launch app
3. Verify LoginPage appears
4. Click a sign-in button
5. Complete authentication
6. Verify navigation to HomePage
7. Verify greeting shows correct user name

### Test Logout
1. Navigate to Profile tab
2. Click "Sign Out"
3. Confirm sign out
4. Verify navigation to LoginPage
5. Verify auth data is cleared

### Test Persistent Login
1. Login to the app
2. Close the app completely
3. Relaunch the app
4. Verify app goes directly to HomePage
5. Verify greeting shows correct user name

## Security Best Practices

### ? Implemented
- SecureStorage for auth tokens
- Authentication state validation
- Proper logout flow
- Token-based authentication

### ?? To Implement
- Token refresh mechanism
- Biometric authentication option
- Session timeout handling
- Certificate pinning for API calls
- Encrypted local data storage

## UI/UX Features

### Design Elements
- **Colors**:
  - Google button: White (#FFFFFF) with Google blue accent
  - Facebook button: Facebook blue (#1877F2)
  - Email button: Transparent with border
  - Background: Dark theme (#0f172a)

- **Typography**:
  - App name: Bold, 36px
  - Welcome: Bold, 28px
  - Buttons: Bold, 16px
  - Legal text: 12px

- **Spacing**:
  - Consistent 15-30px spacing
  - Proper padding: 30px page padding
  - Centered content with ScrollView

- **Interactions**:
  - Tap gesture recognizers for all buttons
  - Loading indicator during authentication
  - Smooth transitions between pages

### Accessibility
- High contrast colors
- Proper font sizes
- Semantic button labels
- Touch target sizes (56px height)

## Future Enhancements

### Short-term
- [ ] Implement actual Azure AD B2C integration
- [ ] Add email/password authentication
- [ ] Implement "Remember Me" functionality
- [ ] Add forgot password flow
- [ ] Social profile picture sync

### Long-term
- [ ] Biometric authentication (Face ID, Touch ID, Fingerprint)
- [ ] Multi-factor authentication (2FA)
- [ ] Social account linking
- [ ] Sign in with Apple
- [ ] Single Sign-On (SSO) support
- [ ] OAuth 2.0 for third-party integrations

## Troubleshooting

### Issue: "Not Authenticated" after login
**Solution**: Check SecureStorage permissions on the device

### Issue: Infinite loading on login
**Solution**: Verify network connection and Azure AD B2C configuration

### Issue: Profile shows default name
**Solution**: Ensure `SaveAuthenticationAsync` is called with correct user data

### Issue: Can't log out
**Solution**: Check that `ClearAuthenticationAsync` is being called properly

## Documentation References

- [Azure AD B2C Documentation](https://docs.microsoft.com/azure/active-directory-b2c/)
- [MSAL.NET Documentation](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)
- [.NET MAUI Authentication](https://docs.microsoft.com/dotnet/maui/data-cloud/authentication/)
- [SecureStorage API](https://docs.microsoft.com/dotnet/maui/platform-integration/storage/secure-storage)

---

**Note**: Remember to configure Azure AD B2C and replace demo login with actual authentication before deploying to production!
