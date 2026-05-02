namespace WarrancyApplication.Services;

/// <summary>
/// Credentials returned by the native Google Sign In flow.
/// </summary>
public record GoogleSignInResult(
    string IdToken,
    string? Email,
    string? DisplayName);

/// <summary>
/// Platform-agnostic service that drives Google Sign-In via OAuth2 PKCE
/// using MAUI's WebAuthenticator (system browser on both Android and iOS).
/// </summary>
public interface IGoogleSignInService
{
    Task<GoogleSignInResult?> SignInAsync();
}
