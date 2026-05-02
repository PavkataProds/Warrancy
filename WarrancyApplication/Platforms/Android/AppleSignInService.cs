using WarrancyApplication.Services;

namespace WarrancyApplication.Services;

/// <summary>
/// Android stub for IAppleSignInService.
/// Apple Sign In is not required (or natively available) on Android.
/// The sign-in button is hidden on Android via OnPlatform in the XAML.
/// </summary>
public class AppleSignInService : IAppleSignInService
{
    public bool IsAvailable => false;

    public Task<AppleSignInResult?> SignInAsync() =>
        Task.FromResult<AppleSignInResult?>(null);
}
