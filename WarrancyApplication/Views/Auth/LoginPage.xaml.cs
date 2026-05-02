using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Shared;

namespace WarrancyApplication.Views.Auth;

public partial class LoginPage : ContentPage
{
    private readonly AuthenticationService _authService;
    private readonly UserApiClient _userApiClient;

    public LoginPage()
    {
        InitializeComponent();
        _authService = AuthenticationService.Instance;
        _userApiClient = new UserApiClient();
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        await SignInWithEntra();
    }

    private async void OnGoogleSignInClicked(object sender, EventArgs e)
    {
        // Google sign-in goes through Microsoft Entra's federated identity
        // The user will be redirected to Google's sign-in page via Entra
        await SignInWithEntra("google.com");
    }

    private async void OnAppleSignInClicked(object sender, EventArgs e)
    {
        await SignInWithAppleNativeAsync();
    }

    /// <summary>
    /// Native Apple Sign In flow — bypasses Entra entirely.
    /// Calls ASAuthorizationAppleIDProvider on iOS/MacCatalyst, then exchanges
    /// the Apple identity token for backend-issued long-lived tokens.
    /// </summary>
    private async Task SignInWithAppleNativeAsync()
    {
        try
        {
            await ShowLoadingAsync(true);
            Debug.WriteLine("[LoginPage] Starting native Apple Sign In...");

            var appleService = IPlatformApplication.Current!.Services
                .GetRequiredService<IAppleSignInService>();

            if (!appleService.IsAvailable)
            {
                await DisplayAlert("Not Available", "Apple Sign In is only available on iOS and macOS.", "OK");
                return;
            }

            AppleSignInResult? credential;
            try
            {
                credential = await appleService.SignInAsync();
            }
            catch (TaskCanceledException)
            {
                Debug.WriteLine("[LoginPage] Apple Sign In cancelled by user");
                await DisplayAlert("Cancelled", "Sign-in was cancelled.", "OK");
                return;
            }

            if (credential is null)
            {
                await DisplayAlert("Sign-In Failed",
                    "Apple Sign In did not return credentials. Please try again.", "OK");
                return;
            }

            Debug.WriteLine($"[LoginPage] Apple credential received — userId: {credential.UserId}, " +
                            $"email: {credential.Email}, name: {credential.GivenName} {credential.FamilyName}");

            var name       = BuildAppleName(credential);
            var deviceInfo = $"{DeviceInfo.Platform} {DeviceInfo.Model} ({DeviceInfo.Name})";

            var exchangeResult = await _authService.ExchangeAppleTokenAsync(
                credential.IdentityToken,
                credential.Email,
                name,
                deviceInfo);

            if (!exchangeResult.Success)
            {
                Debug.WriteLine($"[LoginPage] Apple exchange failed: {exchangeResult.Error}");
#if DEBUG
                await DisplayAlert("Sign-In Failed",
                    $"Apple exchange error:\n{exchangeResult.Error}", "OK");
#else
                await DisplayAlert("Sign-In Failed",
                    "Could not authenticate with Apple. Please try again.", "OK");
#endif
                return;
            }

            string userName  = exchangeResult.Name;
            string userEmail = exchangeResult.Email;
            Guid   userGuid  = exchangeResult.UserId;

            // Check / ensure the DB user record is up to date
            try
            {
                var existingUser = await _userApiClient.GetCurrentUserAsync();
                if (existingUser != null)
                {
                    bool isPlaceholderDbName = existingUser.Name is "Unknown User" or "User" or null or "";
                    if (!isPlaceholderDbName)
                        userName = existingUser.Name;

                    // Fix backend placeholder email if we now have the real one
                    if (existingUser.Email.EndsWith("@warrancy.onmicrosoft.com") &&
                        !string.IsNullOrEmpty(userEmail) &&
                        !userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                    {
                        await _userApiClient.FixEmailAsync(userEmail);
                    }
                }
                else
                {
                    var registered = await _userApiClient.RegisterMeAsync(userName, userEmail, "Apple");
                    if (registered != null)
                    {
                        if (!string.IsNullOrEmpty(registered.Name) && registered.Name != "User")
                            userName = registered.Name;
                        if (!string.IsNullOrEmpty(registered.Email))
                            userEmail = registered.Email;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[LoginPage] Warning: Could not fetch/create user from DB: {ex.Message}");
            }

            // Persist the final resolved name
            await _authService.UpdateStoredNameAsync(userName);

            Debug.WriteLine($"[LoginPage] Apple Sign In complete — userId: {userGuid}, name: {userName}, email: {userEmail}");

            // Language selection (first sign-in only)
            if (!Preferences.Get("language_chosen", false))
            {
#if ANDROID
                var langModal = new LanguagePickerModal();
                await Navigation.PushModalAsync(langModal, false);
                while (Navigation.ModalStack.Contains(langModal))
                    await Task.Delay(50);
                var langCode = langModal.ChosenLanguageCode;
#else
                var langChoice = await DisplayActionSheet(
                    "Choose your language / Изберете език",
                    null, null,
                    "English", "Български");
                var langCode = langChoice == "Български" ? "bg" : "en";
#endif
                Preferences.Set("app_language", langCode);
                Preferences.Set("language_chosen", true);
                Services.LocalizationService.Instance.SetLanguage(langCode);
            }

            // ToS acceptance (first sign-in only)
            if (!Preferences.Get("tos_accepted", false))
            {
                bool accepted = await ShowTosAcceptanceAsync();
                if (!accepted)
                {
                    await _authService.ClearAuthenticationAsync();
                    await ShowLoadingAsync(false);
                    return;
                }
                Preferences.Set("tos_accepted", true);
            }

            // Navigate to main app
#if ANDROID
            Application.Current!.MainPage = new AppShell();
#else
            Application.Current!.MainPage = new MainTabbedPage();
#endif

            // Show onboarding tutorial on first sign-in
            if (true || !Preferences.Get("tutorial_shown", false))
            {
                await Task.Delay(400);
                await Application.Current!.MainPage.Navigation.PushModalAsync(
                    new Views.Shared.TutorialPage(), animated: true);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Apple Sign In error: {ex.Message}");
            await DisplayAlert("Authentication Error",
                $"Failed to sign in with Apple. Please try again.\n\nError: {ex.Message}", "OK");
        }
        finally
        {
            await ShowLoadingAsync(false);
        }
    }

    private static string BuildAppleName(AppleSignInResult credential)
    {
        var given  = credential.GivenName  ?? "";
        var family = credential.FamilyName ?? "";
        return $"{given} {family}".Trim();
    }

    /// <summary>
    /// Clear MSAL cache to resolve keychain access group issues
    /// </summary>
    private async Task ClearMsalCacheAsync()
    {
        try
        {
            Debug.WriteLine("[LoginPage] Clearing MSAL cache to resolve keychain issues...");
            var accounts = await EntraConfig.PublicClientApp.GetAccountsAsync();
            
            foreach (var account in accounts)
            {
                await EntraConfig.PublicClientApp.RemoveAsync(account);
                Debug.WriteLine($"[LoginPage] Removed cached account: {account.Username}");
            }
            
            Debug.WriteLine("[LoginPage] MSAL cache cleared successfully");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Error clearing MSAL cache: {ex.Message}");
        }
    }

    /// <summary>
    /// Force recreate MSAL client to ensure correct keychain configuration
    /// </summary>
    private async Task RecreateClientAsync()
    {
        try
        {
            Debug.WriteLine("[LoginPage] Recreating MSAL client with fresh keychain configuration...");
            
            // Clear existing cache first
            await ClearMsalCacheAsync();
            
            // Reset and force recreation of the MSAL client
            EntraConfig.ResetClientApp();
            
            Debug.WriteLine("[LoginPage] MSAL client reset - will be recreated on next access");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Error recreating MSAL client: {ex.Message}");
        }
    }

    private async Task SignInWithEntra(string? domainHint = null)
    {
        try
        {
            // Show loading with animation
            await ShowLoadingAsync(true);

            Debug.WriteLine("[LoginPage] Starting authentication with Microsoft Entra...");

            // Get the MSAL public client application
            var publicClientApp = EntraConfig.PublicClientApp;

            // Check if there are cached accounts for silent auth
            var accounts = await publicClientApp.GetAccountsAsync();
            AuthenticationResult? authResult = null;

            // For federated providers (Apple, Google), always skip silent auth and force a
            // completely fresh interactive login. This prevents MSAL from embedding a
            // login_hint/username in the request, which Entra would forward to the external
            // provider (Apple/Google) causing "Parameter not allowed" errors.
            bool isFederatedProvider = !string.IsNullOrEmpty(domainHint);

            // Try silent auth first if we have cached accounts (Entra-direct login only)
            bool sessionExpired = false;
            if (accounts.Any() && !isFederatedProvider)
            {
                try
                {
                    Debug.WriteLine("[LoginPage] Attempting silent authentication...");
                    authResult = await publicClientApp
                        .AcquireTokenSilent(EntraConfig.Scopes, accounts.FirstOrDefault())
                        .ExecuteAsync();
                    
                    Debug.WriteLine("[LoginPage] Silent authentication successful!");
                }
                catch (MsalUiRequiredException ex)
                {
                    Debug.WriteLine($"[LoginPage] Silent authentication failed - UI required: {ex.ErrorCode}");
                    
                    // Detect expired session (AADSTS50133) or invalid grant - these require
                    // a full fresh login, not just re-selecting the same account.
                    if (ex.Message.Contains("AADSTS50133", StringComparison.OrdinalIgnoreCase) ||
                        ex.Message.Contains("AADSTS50076", StringComparison.OrdinalIgnoreCase) ||
                        ex.Message.Contains("AADSTS50079", StringComparison.OrdinalIgnoreCase) ||
                        ex.ErrorCode.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.WriteLine("[LoginPage] Session expired or invalid grant detected - will force fresh login");
                        sessionExpired = true;
                    }
                    // Will fall through to interactive auth
                }
            }

            // If silent auth didn't work, do interactive auth
            if (authResult == null)
            {
                // Always clear stale MSAL accounts before interactive auth. This prevents
                // MSAL from sending a login_hint to Entra, which would be forwarded to
                // federated providers (Apple/Google) as a "username" parameter they reject.
                if (accounts.Any())
                {
                    Debug.WriteLine("[LoginPage] Clearing stale MSAL accounts before interactive auth...");
                    foreach (var account in accounts)
                    {
                        try
                        {
                            await publicClientApp.RemoveAsync(account);
                            Debug.WriteLine($"[LoginPage] Removed stale account: {account.Username}");
                        }
                        catch (Exception removeEx)
                        {
                            Debug.WriteLine($"[LoginPage] Warning: Could not remove account: {removeEx.Message}");
                        }
                    }
                }

                Debug.WriteLine($"[LoginPage] Starting interactive authentication (domainHint={domainHint ?? "none"}, sessionExpired={sessionExpired})...");
                
                var extraParams = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(domainHint))
                    extraParams["domain_hint"] = domainHint;

                // Federated providers (Apple, Google): always use ForceLogin to guarantee no
                // login_hint/username is passed downstream to the external provider.
                // For direct Entra login: use ForceLogin only when session expired, otherwise SelectAccount.
                var prompt = (isFederatedProvider || sessionExpired) ? Prompt.ForceLogin : Prompt.SelectAccount;
                Debug.WriteLine($"[LoginPage] Using prompt: {prompt} (federated={isFederatedProvider})");

#if ANDROID
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithParentActivityOrWindow(EntraConfig.ParentWindow)
                    .WithPrompt(prompt);
                if (extraParams.Count > 0)
                    builder = builder.WithExtraQueryParameters(extraParams);
                authResult = await builder.ExecuteAsync();
#elif IOS || MACCATALYST
                // For iOS, use system browser (Safari View Controller) instead of embedded web view
                // This complies with Google's "Use secure browsers" policy
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithUseEmbeddedWebView(false)
                    .WithPrompt(prompt);
                if (extraParams.Count > 0)
                    builder = builder.WithExtraQueryParameters(extraParams);
                authResult = await builder.ExecuteAsync();
#else
                var builder = publicClientApp
                    .AcquireTokenInteractive(EntraConfig.Scopes)
                    .WithPrompt(prompt);
                if (extraParams.Count > 0)
                    builder = builder.WithExtraQueryParameters(extraParams);
                authResult = await builder.ExecuteAsync();
#endif
            }

            if (authResult != null)
            {
                Debug.WriteLine("[LoginPage] Authentication successful!");
                Debug.WriteLine($"[LoginPage] User: {authResult.Account?.Username}");

                // Extract user information
                string userId = authResult.UniqueId ?? authResult.Account?.HomeAccountId?.Identifier ?? Guid.NewGuid().ToString();
                
                // Extract display name from claims.
                // Entra External ID (CIAM) does not emit a "name" claim in access tokens for
                // custom API scopes. Use given_name + family_name (added as optional claims in
                // Azure Portal → App Registrations → Token configuration) as the primary source.
                string? givenName  = authResult.ClaimsPrincipal?.FindFirst("given_name")?.Value;
                string? familyName = authResult.ClaimsPrincipal?.FindFirst("family_name")?.Value;
                string? fullNameFromParts = (givenName, familyName) switch
                {
                    ({ Length: > 0 }, { Length: > 0 }) => $"{givenName} {familyName}",
                    ({ Length: > 0 }, _)               => givenName,
                    (_, { Length: > 0 })               => familyName,
                    _                                  => null
                };
                string userName =
                    authResult.ClaimsPrincipal?.FindFirst("name")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name")?.Value
                    ?? fullNameFromParts
                    ?? "User";
                
                // Extract email - try multiple claim types for external providers
                string userEmail = 
                    // Try standard email claims first (most common for external providers)
                    authResult.ClaimsPrincipal?.FindFirst("email")?.Value 
                    ?? authResult.ClaimsPrincipal?.FindFirst("emails")?.Value
                    // Try account username if it's a real email (not Entra internal)
                    ?? (authResult.Account?.Username?.Contains("@") == true && 
                        !authResult.Account.Username.Contains("@warrancy.onmicrosoft.com") 
                        ? authResult.Account.Username 
                        : null)
                    // Try preferred_username
                    ?? authResult.ClaimsPrincipal?.FindFirst("preferred_username")?.Value
                    // Try standard claim types
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/upn")?.Value
                    // Try Entra-specific claims
                    ?? authResult.ClaimsPrincipal?.FindFirst("signInNames.emailAddress")?.Value
                    ?? authResult.ClaimsPrincipal?.FindFirst("extension_SignInName")?.Value
                    ?? "";

                // If we still don't have a valid email or it's the Entra internal one, search all claims
                if (string.IsNullOrEmpty(userEmail) || userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                {
                    Debug.WriteLine("[LoginPage] Primary email not found or is Entra internal, searching all claims...");
                    
                    // Try to find any claim that looks like a real email
                    var emailClaim = authResult.ClaimsPrincipal?.Claims
                        .FirstOrDefault(c => !string.IsNullOrEmpty(c.Value) &&
                                            c.Value.Contains("@") && 
                                            !c.Value.Contains("@warrancy.onmicrosoft.com") &&
                                            c.Value.Contains(".") &&
                                            // Must be a reasonable email format
                                            System.Text.RegularExpressions.Regex.IsMatch(c.Value, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));
                    
                    if (emailClaim != null)
                    {
                        userEmail = emailClaim.Value;
                        Debug.WriteLine($"[LoginPage] Found real email in claim '{emailClaim.Type}': {userEmail}");
                    }
                    else if (userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                    {
                        Debug.WriteLine($"[LoginPage] WARNING: Only found Entra internal email: {userEmail}");
                        Debug.WriteLine("[LoginPage] This may not be the user's real email address");
                    }
                }

                // ── FALLBACK: Decode the raw ID token directly ──
                // MSAL's ClaimsPrincipal may be empty or incomplete for Apple federated
                // users through Entra CIAM (the access token omits profile claims for
                // custom API scopes, and the ID token parsing may differ by provider).
                // Decoding the raw JWT guarantees we see every claim the server issued.
                if (string.IsNullOrEmpty(userEmail) || userName == "User")
                {
                    Debug.WriteLine("[LoginPage] Email or name still missing — decoding raw ID token as fallback...");
                    try
                    {
                        var rawIdToken = authResult.IdToken;
                        if (!string.IsNullOrEmpty(rawIdToken))
                        {
                            var idClaims = DecodeJwtPayload(rawIdToken);

                            Debug.WriteLine("[LoginPage] === Raw ID token claims ===");
                            foreach (var kv in idClaims)
                                Debug.WriteLine($"  [{kv.Key}] = {kv.Value}");
                            Debug.WriteLine("[LoginPage] ===========================");

                            // Try to recover email from the ID token
                            if (string.IsNullOrEmpty(userEmail) || userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                            {
                                var idEmail = idClaims.GetValueOrDefault("email")
                                    ?? idClaims.GetValueOrDefault("emails")
                                    ?? idClaims.GetValueOrDefault("preferred_username")
                                    ?? idClaims.GetValueOrDefault("upn");

                                if (!string.IsNullOrEmpty(idEmail) &&
                                    !idEmail.EndsWith("@warrancy.onmicrosoft.com", StringComparison.OrdinalIgnoreCase))
                                {
                                    userEmail = idEmail;
                                    Debug.WriteLine($"[LoginPage] Recovered email from raw ID token: {userEmail}");
                                }
                            }

                            // Try to recover display name from the ID token
                            if (userName == "User")
                            {
                                var idName = idClaims.GetValueOrDefault("name");
                                if (string.IsNullOrEmpty(idName))
                                {
                                    var gn = idClaims.GetValueOrDefault("given_name") ?? "";
                                    var fn = idClaims.GetValueOrDefault("family_name") ?? "";
                                    var combined = $"{gn} {fn}".Trim();
                                    if (!string.IsNullOrEmpty(combined))
                                        idName = combined;
                                }
                                if (!string.IsNullOrEmpty(idName) && idName != "User" && idName != "Unknown User")
                                {
                                    userName = idName;
                                    Debug.WriteLine($"[LoginPage] Recovered name from raw ID token: {userName}");
                                }
                            }
                        }
                        else
                        {
                            Debug.WriteLine("[LoginPage] WARNING: authResult.IdToken is null/empty — no ID token received from Entra");
                        }
                    }
                    catch (Exception idEx)
                    {
                        Debug.WriteLine($"[LoginPage] Could not decode raw ID token: {idEx.Message}");
                    }

                    // Also try the raw ACCESS token — the backend receives this, so logging
                    // its claims helps diagnose middleware user-creation failures.
                    try
                    {
                        var accessClaims = DecodeJwtPayload(authResult.AccessToken);
                        Debug.WriteLine("[LoginPage] === Raw ACCESS token claims (what backend sees) ===");
                        foreach (var kv in accessClaims)
                            Debug.WriteLine($"  [{kv.Key}] = {kv.Value}");
                        Debug.WriteLine("[LoginPage] ================================================");
                    }
                    catch (Exception atEx)
                    {
                        Debug.WriteLine($"[LoginPage] Could not decode access token: {atEx.Message}");
                    }
                }

                // Determine provider from email or claims
                string provider = DetermineProvider(userEmail, authResult);

                Debug.WriteLine($"[LoginPage] ===== Authentication Result =====");
                Debug.WriteLine($"[LoginPage] User ID: {userId}");
                Debug.WriteLine($"[LoginPage] Display Name from token: {userName}");
                Debug.WriteLine($"[LoginPage] Email: {userEmail}");
                Debug.WriteLine($"[LoginPage] Provider: {provider}");
                Debug.WriteLine($"[LoginPage] ================================");
                
                // Debug: Print all claims to see what we're getting
                Debug.WriteLine("[LoginPage] All claims received:");
                foreach (var claim in authResult.ClaimsPrincipal?.Claims ?? Enumerable.Empty<System.Security.Claims.Claim>())
                {
                    Debug.WriteLine($"  [{claim.Type}] = {claim.Value}");
                }
                Debug.WriteLine("[LoginPage] ================================");

                // Ensure we have a valid GUID for userId
                Guid userGuid;
                if (!Guid.TryParse(userId, out userGuid))
                {
                    userGuid = GenerateDeterministicGuid(userId);
                    Debug.WriteLine($"[LoginPage] Generated GUID from user ID: {userGuid}");
                }

                // IMPORTANT FIX: First save authentication with token for API calls to work
                await _authService.SaveAuthenticationAsync(
                    authResult.AccessToken,
                    userGuid,
                    userName, // Temporary - will be updated below if user exists in DB
                    userEmail,
                    provider
                );

                Debug.WriteLine("[LoginPage] Initial authentication saved");

                // Exchange the Entra token for long-lived backend tokens.
                // This gives us a 365-day refresh token so the session survives
                // indefinitely without requiring MSAL / Entra again.
                var exchanged = await _authService.ExchangeEntraTokenForBackendTokensAsync();
                Debug.WriteLine($"[LoginPage] Backend token exchange: {(exchanged ? "success" : "failed (will retry later)")}");

                // Now check if user exists in database and get their current name
                try
                {
                    Debug.WriteLine("[LoginPage] Checking for existing user in database...");
                    var existingUser = await _userApiClient.GetCurrentUserAsync();
                    
                    if (existingUser != null)
                    {
                        Debug.WriteLine($"[LoginPage] Found existing user in database: {existingUser.Name}");
                        Debug.WriteLine($"[LoginPage] Database name: '{existingUser.Name}' vs Token name: '{userName}'");
                        Debug.WriteLine($"[LoginPage] Database email: '{existingUser.Email}' vs Token email: '{userEmail}'");
                        
                        // Fix placeholder email: if the backend has an Entra internal email
                        // but we have the real email from MSAL, send it to the backend
                        if (existingUser.Email.EndsWith("@warrancy.onmicrosoft.com") &&
                            !string.IsNullOrEmpty(userEmail) &&
                            !userEmail.EndsWith("@warrancy.onmicrosoft.com"))
                        {
                            Debug.WriteLine($"[LoginPage] Backend has placeholder email, fixing: {existingUser.Email} -> {userEmail}");
                            var emailFixed = await _userApiClient.FixEmailAsync(userEmail);
                            if (emailFixed)
                            {
                                Debug.WriteLine($"[LoginPage] Email fixed successfully in backend");
                                existingUser.Email = userEmail;
                            }
                            else
                            {
                                Debug.WriteLine("[LoginPage] Warning: Could not fix email in backend");
                            }
                        }
                        
                        // Only treat the DB name as authoritative when it's a genuinely
                        // user-edited value. "Unknown User" / "User" are backend placeholders
                        // written by UserSyncMiddleware when the access token lacks name claims.
                        // In that case, the MSAL ID-token name is more correct and must win.
                        bool isPlaceholderDbName = existingUser.Name
                            is "Unknown User" or "User" or null or "";

                        if (!isPlaceholderDbName && existingUser.Name != userName)
                        {
                            // Real user-edited name in DB → preserve it
                            Debug.WriteLine($"[LoginPage] Using updated name from database: {existingUser.Name}");
                            userName = existingUser.Name;

                            await _authService.SaveAuthenticationAsync(
                                authResult.AccessToken,
                                userGuid,
                                userName,
                                userEmail,
                                provider
                            );

                            Debug.WriteLine("[LoginPage] Authentication updated with database name");
                        }
                        else if (isPlaceholderDbName && !string.IsNullOrEmpty(userName) && userName != "User")
                        {
                            // DB has a middleware-written placeholder — push the real MSAL name to the backend
                            Debug.WriteLine($"[LoginPage] DB has placeholder name '{existingUser.Name}', updating with MSAL name: {userName}");
                            try
                            {
                                var updateDto = new UserInfo
                                {
                                    Id = existingUser.Id,
                                    Name = userName,
                                    Email = existingUser.Email,
                                    ProfilePictureUrl = existingUser.ProfilePictureUrl
                                };
                                await _userApiClient.UpdateUserAsync(updateDto);
                                Debug.WriteLine("[LoginPage] Placeholder name updated successfully in database");
                            }
                            catch (Exception nameEx)
                            {
                                Debug.WriteLine($"[LoginPage] Warning: Could not update placeholder name in DB: {nameEx.Message}");
                            }
                        }
                        else
                        {
                            Debug.WriteLine($"[LoginPage] Database name matches token name, no update needed");
                        }
                    }
                    else
                    {
                        Debug.WriteLine("[LoginPage] User not found in database — explicitly registering now");
                        // Middleware-based creation may have silently failed (e.g. access token
                        // missing email/name claims for Apple). Explicitly register the user
                        // using the richer data collected from the MSAL ID token.
                        var registeredUser = await _userApiClient.RegisterMeAsync(userName, userEmail, provider);
                        if (registeredUser != null)
                        {
                            Debug.WriteLine($"[LoginPage] Explicit registration succeeded: {registeredUser.Name} ({registeredUser.Email})");
                            // If the backend returned a corrected name/email, use that
                            if (!string.IsNullOrEmpty(registeredUser.Name) && registeredUser.Name != "User")
                                userName = registeredUser.Name;
                            if (!string.IsNullOrEmpty(registeredUser.Email) && !registeredUser.Email.EndsWith("@warrancy.onmicrosoft.com"))
                                userEmail = registeredUser.Email;
                            await _authService.SaveAuthenticationAsync(
                                authResult.AccessToken, userGuid, userName, userEmail, provider);
                        }
                        else
                        {
                            Debug.WriteLine("[LoginPage] Warning: explicit registration also failed — user may not be in DB");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[LoginPage] Warning: Could not fetch user from database: {ex.Message}");
                    Debug.WriteLine("[LoginPage] Continuing with token name (user may be new or backend unavailable)");
                }

                Debug.WriteLine($"[LoginPage] Final name being used: {userName}");

                // Show language selection on first sign-in only.
                // We use a dedicated boolean flag instead of checking whether
                // "app_language" is empty, because LocalizationService.SetLanguage
                // has an early-return when the requested language matches the
                // current one (default "en") and would skip persisting the value.
                if (!Preferences.Get("language_chosen", false))
                {
#if ANDROID
                    var langModal = new LanguagePickerModal();
                    await Navigation.PushModalAsync(langModal, false);
                    while (Navigation.ModalStack.Contains(langModal))
                        await Task.Delay(50);
                    var langCode = langModal.ChosenLanguageCode;
#else
                    var langChoice = await DisplayActionSheet(
                        "Choose your language / Изберете език",
                        null, null,
                        "English", "Български");
                    var langCode = langChoice == "Български" ? "bg" : "en";
#endif
                    Preferences.Set("app_language", langCode);
                    Preferences.Set("language_chosen", true);
                    Services.LocalizationService.Instance.SetLanguage(langCode);
                }

                // Require ToS acceptance on first use
                if (!Preferences.Get("tos_accepted", false))
                {
                    bool accepted = await ShowTosAcceptanceAsync();
                    if (!accepted)
                    {
                        await ClearMsalCacheAsync();
                        await ShowLoadingAsync(false);
                        return;
                    }
                    Preferences.Set("tos_accepted", true);
                }

                // Navigate to main app
#if ANDROID
                // Use AppShell on Android — Shell renders the tab bar at the bottom
                // via BottomNavigationView, which is the correct Android UX pattern.
                Application.Current!.MainPage = new AppShell();
#else
                // Use MainTabbedPage on iOS — Shell has a rendering bug on .NET 9 iOS.
                // See SHELL_BUG_NET9_IOS.md for details.
                Application.Current!.MainPage = new MainTabbedPage();
#endif
                // Show onboarding tutorial on first sign-in
                // TODO: remove true before release — only for testing
                if (true || !Preferences.Get("tutorial_shown", false))
                {
                    await Task.Delay(400); // let the main page finish rendering
                    await Application.Current!.MainPage.Navigation.PushModalAsync(
                        new Views.Shared.TutorialPage(), animated: true);
                }
            }
            else
            {
                throw new InvalidOperationException("Authentication result is null");
            }
        }
        catch (MsalClientException ex) when (ex.ErrorCode == "authentication_canceled")
        {
            Debug.WriteLine("[LoginPage] User cancelled authentication");
            await DisplayAlert("Cancelled", "Sign-in was cancelled.", "OK");
        }
        catch (MsalServiceException ex) when (
            ex.Message.Contains("AADSTS50133", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("invalid_request", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("AADSTS50076", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("AADSTS50079", StringComparison.OrdinalIgnoreCase))
        {
            // Session expired or invalid request during interactive auth.
            // Clear everything and retry automatically once.
            Debug.WriteLine($"[LoginPage] Session/request error detected: {ex.ErrorCode} - auto-clearing cache and retrying");
            await ClearMsalCacheAsync();
            EntraConfig.ResetClientApp();
            
            await DisplayAlert("Session Expired",
                "Your previous session has expired. Please sign in again.",
                "OK");
        }
        catch (MsalException ex)
        {
            Debug.WriteLine($"[LoginPage] MSAL error: {ex.ErrorCode} - {ex.Message}");
            
            // Check if this is a keychain access error
            if (ex.Message.Contains("keychain", StringComparison.OrdinalIgnoreCase) || 
                ex.Message.Contains("entitlements", StringComparison.OrdinalIgnoreCase) ||
                ex.ErrorCode.Contains("missing_entitlements", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("com.com", StringComparison.OrdinalIgnoreCase))
            {
                Debug.WriteLine("[LoginPage] Detected keychain access error - recreating MSAL client");
                await RecreateClientAsync();
                
                await DisplayAlert("Keychain Error Fixed", 
                    $"Keychain configuration has been reset. Please try signing in again.\n\nThe issue: {ex.ErrorCode}\n{ex.Message}", 
                    "Try Again");
            }
            else if (ex.Message.Contains("Parameter not allowed", StringComparison.OrdinalIgnoreCase) ||
                     ex.Message.Contains("invalid_request", StringComparison.OrdinalIgnoreCase))
            {
                Debug.WriteLine("[LoginPage] Detected federated provider parameter error - clearing cache");
                await ClearMsalCacheAsync();

                // Special case: user tried to sign in with Apple but their Apple ID email
                // matches an existing Google account. Entra tries to re-verify via Google
                // and passes "username" which Google rejects with "Parameter not allowed".
                if (domainHint == "apple.com")
                {
                    await DisplayAlert("Account Already Exists",
                        "Your Apple ID email is already linked to an existing account. " +
                        "Please sign in with Google instead, or use an Apple ID with a different email address.",
                        "OK");
                }
                else
                {
                    await DisplayAlert("Sign-In Issue",
                        "There was a problem with the cached sign-in data. Please try again.",
                        "OK");
                }
            }
            else
            {
                await DisplayAlert("Authentication Error", $"Failed to sign in.\n\nError: {ex.ErrorCode}\n{ex.Message}", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[LoginPage] Authentication error: {ex.Message}");
            await DisplayAlert("Authentication Error", $"Failed to sign in. Please try again.\n\nError: {ex.Message}", "OK");
        }
        finally
        {
            await ShowLoadingAsync(false);
        }
    }

    private string DetermineProvider(string email, AuthenticationResult authResult)
    {
        // Try to determine from identity provider claim
        var idpClaim = authResult.ClaimsPrincipal?.FindFirst("idp")?.Value;
        if (!string.IsNullOrEmpty(idpClaim))
        {
            if (idpClaim.Contains("google", StringComparison.OrdinalIgnoreCase))
                return "Google";
            if (idpClaim.Contains("facebook", StringComparison.OrdinalIgnoreCase))
                return "Facebook";
            if (idpClaim.Contains("apple", StringComparison.OrdinalIgnoreCase) ||
                idpClaim.Contains("com.warrancy.mobile.signin", StringComparison.OrdinalIgnoreCase))
                return "Apple";
        }

        // Fallback: check email domain
        if (email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase))
            return "Google";
        if (email.EndsWith("@privaterelay.appleid.com", StringComparison.OrdinalIgnoreCase))
            return "Apple";
        
        // Default to the issuer or "Microsoft"
        return "Microsoft Entra";
    }

    private static Guid GenerateDeterministicGuid(string input)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        var hash = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
        return new Guid(hash);
    }

    /// <summary>
    /// Decode the payload section of a JWT token to extract claims.
    /// This is NOT for validation (MSAL/backend handle that) — it's a fallback for
    /// when MSAL's ClaimsPrincipal is empty or missing claims (common with Apple federated
    /// tokens through Entra CIAM).
    /// </summary>
    private static Dictionary<string, string> DecodeJwtPayload(string jwt)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var parts = jwt.Split('.');
        if (parts.Length < 2) return dict;

        var payload = parts[1]
            .Replace('-', '+')
            .Replace('_', '/');
        switch (payload.Length % 4)
        {
            case 2: payload += "=="; break;
            case 3: payload += "="; break;
        }

        var bytes = Convert.FromBase64String(payload);
        var json = System.Text.Encoding.UTF8.GetString(bytes);

        using var doc = System.Text.Json.JsonDocument.Parse(json);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                dict[prop.Name] = prop.Value.GetString() ?? "";
            else if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                // Handle array claims like "emails": ["user@example.com"]
                foreach (var item in prop.Value.EnumerateArray())
                {
                    if (item.ValueKind == System.Text.Json.JsonValueKind.String &&
                        !string.IsNullOrEmpty(item.GetString()))
                    {
                        dict[prop.Name] = item.GetString()!;
                        break;
                    }
                }
            }
        }
        return dict;
    }

    private async Task ShowLoadingAsync(bool show)
    {
        if (show)
        {
            LoadingContainer.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            LoadingContainer.Opacity = 0;
            await LoadingContainer.FadeTo(1, 250, Easing.CubicOut);
        }
        else
        {
            await LoadingContainer.FadeTo(0, 200, Easing.CubicIn);
            LoadingIndicator.IsRunning = false;
            LoadingContainer.IsVisible = false;
        }
    }

    /// <summary>Shows a ToS + Privacy acceptance dialog.</summary>
    private async Task<bool> ShowTosAcceptanceAsync()
    {
#if ANDROID
        var tosModal = new TosAcceptanceModal();
        await Navigation.PushModalAsync(tosModal, false);
        while (Navigation.ModalStack.Contains(tosModal))
            await Task.Delay(50);
        return tosModal.WasAccepted;
#elif IOS || MACCATALYST
        var tcs = new TaskCompletionSource<bool>();
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var alert = UIKit.UIAlertController.Create(
                "Terms & Privacy Policy",
                "By using Warrancy you agree to our Terms of Service and Privacy Policy. You must accept to continue.",
                UIKit.UIAlertControllerStyle.Alert);
            alert.AddAction(UIKit.UIAlertAction.Create("Accept", UIKit.UIAlertActionStyle.Default, _ => tcs.TrySetResult(true)));
            alert.AddAction(UIKit.UIAlertAction.Create("Decline", UIKit.UIAlertActionStyle.Destructive, _ => tcs.TrySetResult(false)));
            Platform.GetCurrentUIViewController()?.PresentViewController(alert, animated: true, completionHandler: null);
        });
        return await tcs.Task;
#else
        return await DisplayAlert(
            "Terms & Privacy Policy",
            "By using Warrancy you agree to our Terms of Service and Privacy Policy. You must accept to continue.",
            "Accept", "Decline");
#endif
    }

    private async void OnTermsClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new Settings.TermsOfServicePage());
    }

    private async void OnPrivacyClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new Settings.PrivacyPolicyPage());
    }
}
