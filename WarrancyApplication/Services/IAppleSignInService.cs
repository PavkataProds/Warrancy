namespace WarrancyApplication.Services;

/// <summary>
/// Credentials returned by the native Apple Sign In flow.
/// Email, GivenName and FamilyName are only populated on the FIRST authorisation;
/// subsequent logins return null for those fields — use the backend DB values instead.
/// </summary>
public record AppleSignInResult(
    string IdentityToken,
    string UserId,
    string? Email,
    string? GivenName,
    string? FamilyName);

/// <summary>
/// Platform-specific service that drives the native "Sign in with Apple" flow.
/// On iOS / MacCatalyst this uses ASAuthorizationAppleIDProvider.
/// On Android it is a no-op stub (Apple does not mandate Apple Sign In on Android).
/// </summary>
public interface IAppleSignInService
{
    bool IsAvailable { get; }
    Task<AppleSignInResult?> SignInAsync();
}
