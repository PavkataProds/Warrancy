using AuthenticationServices;
using Foundation;
using UIKit;
using WarrancyApplication.Services;

namespace WarrancyApplication.Services;

/// <summary>
/// iOS / MacCatalyst implementation of IAppleSignInService.
/// Uses ASAuthorizationAppleIDProvider for a fully native "Sign in with Apple" experience.
/// This class is compiled only for iOS and MacCatalyst targets.
/// </summary>
public class AppleSignInService : NSObject, IAppleSignInService,
    IASAuthorizationControllerDelegate,
    IASAuthorizationControllerPresentationContextProviding
{
    private TaskCompletionSource<AppleSignInResult?>? _tcs;

    public bool IsAvailable => true;

    public Task<AppleSignInResult?> SignInAsync()
    {
        _tcs = new TaskCompletionSource<AppleSignInResult?>();

        var provider = new ASAuthorizationAppleIdProvider();
        var request = provider.CreateRequest();
        request.RequestedScopes = new[] { ASAuthorizationScope.Email, ASAuthorizationScope.FullName };

        var controller = new ASAuthorizationController(new[] { (ASAuthorizationRequest)request });
        controller.Delegate = this;
        controller.PresentationContextProvider = this;
        controller.PerformRequests();

        return _tcs.Task;
    }

    // ── Delegate callbacks ───────────────────────────────────────────────

    [Export("authorizationController:didCompleteWithAuthorization:")]
    public void DidComplete(ASAuthorizationController controller, ASAuthorization authorization)
    {
        var credential = authorization.GetCredential<ASAuthorizationAppleIdCredential>();
        if (credential is null)
        {
            _tcs?.TrySetResult(null);
            return;
        }

        var token = credential.IdentityToken is { } tokenData
            ? NSString.FromData(tokenData, NSStringEncoding.UTF8)?.ToString()
            : null;

        if (string.IsNullOrEmpty(token))
        {
            _tcs?.TrySetResult(null);
            return;
        }

        _tcs?.TrySetResult(new AppleSignInResult(
            IdentityToken: token,
            UserId: credential.User,
            Email: credential.Email,
            GivenName: credential.FullName?.GivenName,
            FamilyName: credential.FullName?.FamilyName));
    }

    [Export("authorizationController:didCompleteWithError:")]
    public void DidFail(ASAuthorizationController controller, NSError error)
    {
        // Error code 1001 = ASAuthorizationError.Canceled (user dismissed the sheet)
        if (error.Code == 1001)
            _tcs?.TrySetCanceled();
        else
            _tcs?.TrySetException(new Exception(error.LocalizedDescription));
    }

    // ── Presentation context ─────────────────────────────────────────────

    [Export("presentationAnchorForAuthorizationController:")]
    public UIWindow GetPresentationAnchor(ASAuthorizationController controller)
    {
        // Prefer the foreground-active scene's key window (iOS 13+)
        var scene = UIApplication.SharedApplication.ConnectedScenes
            .OfType<UIWindowScene>()
            .FirstOrDefault(s => s.ActivationState == UISceneActivationState.ForegroundActive);

        return scene?.Windows.FirstOrDefault(w => w.IsKeyWindow)
            ?? scene?.Windows.FirstOrDefault()
            ?? UIApplication.SharedApplication.Windows.First();
    }
}
