# Release Mode API Connection Issue - Fixed

## Problem Summary
When building in **Debug mode**, adding warranties worked fine. However, in **Release mode**, the same API endpoint on Azure failed with "Failed to save warranty".

## Root Causes Identified

### 1. **SSL Certificate Validation Bypass (Main Issue)**
**Problem:** All API clients had `ServerCertificateCustomValidationCallback = true` in both DEBUG and RELEASE modes, which bypasses SSL certificate validation. While this works in DEBUG, Android's stricter network security policies in Release builds can cause issues.

**Fix:** Modified all API clients to only bypass SSL validation in DEBUG mode:
- `Services/WarrantyApiClient.cs`
- `Services/CertificateApiClient.cs`
- `Services/InvoiceApiClient.cs`
- `Services/ContractApiClient.cs`

```csharp
#if DEBUG
// For development - ignore SSL certificate errors for local testing
handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
#else
// For production - use default validation (Azure certificates should be valid)
// handler.ServerCertificateCustomValidationCallback is not set
#endif
```

### 2. **Missing Network Security Configuration**
**Problem:** Android Release builds enforce stricter network security policies without proper configuration.

**Fix:** Created `Resources/xml/network_security_config.xml` with proper configuration:
- Trusts system certificates for Azure (*.azurewebsites.net)
- Allows cleartext traffic for localhost/10.0.2.2 (DEBUG only)
- Properly configured in `AndroidManifest.xml`

### 3. **Build Error - TrimmerRootAssembly**
**Problem:** The `TrimmerRootAssembly` item for `Microsoft.Maui.Controls` was missing the required `RootMode` metadata, causing Release builds to fail.

**Fix:** Added `RootMode="All"` to the TrimmerRootAssembly in `WarrancyApplication.csproj`:
```xml
<TrimmerRootAssembly Include="Microsoft.Maui.Controls" RootMode="All" />
```

## Files Modified

### 1. Services/WarrantyApiClient.cs
- Updated constructor to remove SSL bypass in Release mode

### 2. Services/CertificateApiClient.cs
- Updated constructor to remove SSL bypass in Release mode

### 3. Services/InvoiceApiClient.cs
- Updated constructor to remove SSL bypass in Release mode

### 4. Services/ContractApiClient.cs
- Updated constructor to remove SSL bypass in Release mode

### 5. Resources/xml/network_security_config.xml (NEW)
- Created network security configuration for Android
- Properly configured for both DEBUG and RELEASE
- **Note:** This is in the MAUI-standard `Resources/xml/` location, not `Platforms/Android/Resources/xml/`

### 6. Platforms/Android/AndroidManifest.xml
- Added `android:networkSecurityConfig="@xml/network_security_config"` to application element

### 7. WarrancyApplication.csproj
- Added `RootMode="All"` to TrimmerRootAssembly
- Removed conflicting AndroidResource Remove entry

## Why It Works Now

### Debug Mode:
- Uses `https://10.0.2.2:7292` (Android emulator localhost)
- SSL validation bypassed (safe for local development)
- Cleartext traffic allowed for localhost

### Release Mode:
- Uses `https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net`
- Proper SSL validation enabled (Azure certificates are valid)
- Network security configuration trusts system CAs
- No SSL bypass = secure and compliant with Android security policies

## Testing Instructions

### 1. Clean and Rebuild
```bash
dotnet clean
dotnet build -c Release
```

### 2. Test in Release Mode
1. Build the app in Release configuration
2. Deploy to Android device or emulator
3. Try adding a warranty
4. Verify the warranty is saved successfully

### 3. Verify Logs
Check the Debug output for:
```
[Frontend] WarrantyApiClient initialized with base URL: https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net
[Frontend] Warranty created successfully with ID: <guid>
```

### 4. Check for SSL Errors
If you still see SSL errors, verify:
- Azure endpoint is accessible: `https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net`
- Azure certificate is valid (not expired)
- Device has correct date/time (affects certificate validation)

## Additional Notes

### Azure Certificate Validity
- Azure App Service uses Let's Encrypt certificates by default
- These are trusted by Android's system certificate store
- Should work without any custom configuration

### File Location Important Note
The `network_security_config.xml` file MUST be in `Resources/xml/` (MAUI standard location), not in `Platforms/Android/Resources/xml/`. The MAUI build system automatically copies it to the correct Android location during build.

### If Issues Persist
1. **Check Azure Backend:**
   - Ensure the API is running
   - Check CORS settings
   - Verify authentication is not required (or properly configured)

2. **Check Device Network:**
   - Ensure device has internet connection
   - Try from different network (WiFi vs Mobile data)
   - Check if corporate firewall is blocking Azure

3. **Enable Verbose Logging:**
   Add more detailed logging in the API clients to see exact error messages

### Security Considerations
- ? Release mode now uses proper SSL validation
- ? Debug mode still allows local development
- ? Network security configuration follows Android best practices
- ?? Never deploy with SSL validation bypassed in production

## Expected Behavior Now

| Mode    | Base URL | SSL Validation | Network Config |
|---------|----------|----------------|----------------|
| Debug   | `https://10.0.2.2:7292` | Bypassed | Cleartext allowed for localhost |
| Release | `https://warrancy-axd6evfde0hmh9he.italynorth-01.azurewebsites.net` | Enabled | System CAs trusted |

Both modes should work correctly with their respective backends.
