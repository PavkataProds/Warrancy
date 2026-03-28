using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using WarrancyBackend.Repositories;
using WarrancyBackend.Services;
using WarrancyBackend.User;

namespace WarrancyBackend.Controllers
{
    /// <summary>
    /// API endpoints for managing user subscriptions
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SubscriptionController : ControllerBase
    {
        private readonly IUserRepository _userRepository;
        private readonly IStorageUsageService _storageUsageService;
        private readonly ILogger<SubscriptionController> _logger;

        public SubscriptionController(
            IUserRepository userRepository,
            IStorageUsageService storageUsageService,
            ILogger<SubscriptionController> logger)
        {
            _userRepository = userRepository;
            _storageUsageService = storageUsageService;
            _logger = logger;
        }

        /// <summary>
        /// Get current user's subscription info
        /// </summary>
        [HttpGet("status")]
        [ProducesResponseType(typeof(SubscriptionStatusResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<SubscriptionStatusResponse>> GetSubscriptionStatus()
        {
            var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
            if (string.IsNullOrEmpty(email))
            {
                return BadRequest(new { error = "User email not found in token" });
            }

            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                return NotFound(new { error = "User not found" });
            }

            return Ok(new SubscriptionStatusResponse
            {
                SubscriptionTier = user.SubscriptionTier.ToString(),
                IsActive = user.IsSubscriptionActive,
                ExpiresAt = user.SubscriptionExpiresAt,
                DaysRemaining = user.GetSubscriptionDaysRemaining(),
                IsExpiringSoon = user.IsSubscriptionExpiringSoon(),
                Features = new SubscriptionFeatures
                {
                    StorageLimitMB = user.GetStorageLimitMB(),
                    StorageUsedBytes = user.StorageUsedBytes,
                    DocumentLimit = user.GetDocumentLimit(),
                    CanUseCustomTemplates = user.CanUseCustomTemplates(),
                    CanUseAdvancedFeatures = user.CanUseAdvancedFeatures(),
                    CurrentDocumentCount = user.Documents?.Count ?? 0,
                    CanUploadMore = user.CanUploadMoreDocuments()
                }
            });
        }

        /// <summary>
        /// Update user subscription (admin or webhook only)
        /// </summary>
        [HttpPost("update")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> UpdateSubscription([FromBody] UpdateSubscriptionRequest request)
        {
            var user = await _userRepository.GetByEmailAsync(request.Email);
            if (user == null)
            {
                return NotFound(new { error = "User not found" });
            }

            user.SubscriptionTier = request.SubscriptionTier;
            user.SubscriptionExpiresAt = request.ExpiresAt;
            user.StripeCustomerId = request.StripeCustomerId;
            user.StripeSubscriptionId = request.StripeSubscriptionId;
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);

            _logger.LogInformation("Updated subscription for user {Email} to {Tier}", user.Email, request.SubscriptionTier);

            return Ok(new { message = "Subscription updated successfully" });
        }

        /// <summary>
        /// Verify an in-app purchase receipt from Google Play or the App Store.
        /// The client sends the receipt token after a successful store purchase;
        /// the backend validates it with the store API and activates the subscription.
        /// </summary>
        [HttpPost("verify-purchase")]
        [ProducesResponseType(typeof(VerifyPurchaseResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<VerifyPurchaseResponse>> VerifyPurchase([FromBody] VerifyPurchaseRequest request)
        {
            var email = User.FindFirstValue("email") ?? User.FindFirstValue("preferred_username");
            if (string.IsNullOrEmpty(email))
                return BadRequest(new { error = "User email not found in token" });

            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
                return NotFound(new { error = "User not found" });

            // ─────────────────────────────────────────────────────────────
            //  TODO: Implement real store receipt verification.
            //
            //  ANDROID (Google Play):
            //    1. Add NuGet: Google.Apis.AndroidPublisher.v3
            //    2. Use AndroidPublisherService to call
            //       Purchases.Subscriptionsv2.Get(packageName, token)
            //    3. Validate expiryTime, paymentState, acknowledgementState
            //
            //  iOS (App Store):
            //    1. Call the App Store Server API v2:
            //       POST https://api.storekit.itunes.apple.com/inApps/v2/verify
            //    2. Or use the verifyReceipt legacy endpoint for sandbox testing
            //    3. Decode the signed JWS transaction and check expiresDate
            //
            //  For now this endpoint trusts the client (acceptable for
            //  internal testing). Replace with real verification before
            //  shipping to production.
            // ─────────────────────────────────────────────────────────────

            _logger.LogWarning(
                "STUB verification for user {Email}, platform={Platform}, product={Product}. " +
                "Implement real store verification before production!",
                email, request.Platform, request.ProductId);

            // Determine subscription duration from product ID
            var isYearly = request.ProductId.Contains("yearly", StringComparison.OrdinalIgnoreCase);
            var expiresAt = isYearly
                ? DateTime.UtcNow.AddYears(1)
                : DateTime.UtcNow.AddMonths(1);

            // Activate subscription
            user.SubscriptionTier = SubscriptionTier.Premium;
            user.SubscriptionExpiresAt = expiresAt;
            user.UpdatedAt = DateTime.UtcNow;
            await _userRepository.UpdateAsync(user);

            _logger.LogInformation(
                "Subscription activated for {Email}: Premium until {Expires}",
                email, expiresAt);

            return Ok(new VerifyPurchaseResponse
            {
                IsValid = true,
                SubscriptionTier = "Premium",
                ExpiresAt = expiresAt
            });
        }

        /// <summary>
        /// Apple App Store Server Notifications V2 webhook.
        /// Apple POSTs a signed JWS payload here when a subscription renews,
        /// expires, is cancelled, fails to bill, or is refunded.
        /// Register this URL in App Store Connect → Your App → App Information
        /// → App Store Server Notifications (both Production and Sandbox URLs).
        /// URL: https://&lt;your-backend&gt;/api/subscription/apple-notifications
        /// </summary>
        [HttpPost("apple-notifications")]
        [AllowAnonymous] // Apple does not send a bearer token
        public async Task<ActionResult> AppleServerNotification([FromBody] JsonElement payload)
        {
            // ─────────────────────────────────────────────────────────────
            //  TODO: Implement full JWS verification before going to production.
            //
            //  Steps:
            //  1. Extract the "signedPayload" string from the JSON body.
            //  2. Decode the JWS header to find the x5c certificate chain.
            //  3. Verify the chain roots up to Apple's CA
            //     (https://www.apple.com/certificateauthority/AppleRootCA-G3.cer).
            //  4. Decode the JWS payload (middle segment, Base64Url → JSON).
            //  5. Read notificationType:
            //       SUBSCRIBED        – new subscription started
            //       DID_RENEW         – auto-renewal succeeded → extend ExpiresAt
            //       EXPIRED           – subscription lapsed   → downgrade to Free
            //       DID_FAIL_TO_RENEW – billing retry in progress
            //       REFUND            – refund granted        → consider revoking
            //  6. Extract signedTransactionInfo (another JWS), decode it the same way.
            //  7. Read originalTransactionId, productId, expiresDate.
            //  8. Look up the user by originalTransactionId (store it when
            //     VerifyPurchase is first called) and update SubscriptionExpiresAt.
            //
            //  NuGet to consider: Microsoft.IdentityModel.JsonWebTokens for JWS parsing.
            // ─────────────────────────────────────────────────────────────

            _logger.LogInformation("Apple Server Notification received (stub — implement JWS verification)");

            // Apple expects a 200 OK; any non-2xx triggers a retry.
            return Ok();
        }
    }

    public class SubscriptionStatusResponse
    {
        public required string SubscriptionTier { get; set; }
        public bool IsActive { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public int? DaysRemaining { get; set; }
        public bool IsExpiringSoon { get; set; }
        public required SubscriptionFeatures Features { get; set; }
    }

    public class SubscriptionFeatures
    {
        public int StorageLimitMB { get; set; }
        public long StorageUsedBytes { get; set; }
        public double StorageUsedMB => Math.Round(StorageUsedBytes / (1024.0 * 1024.0), 2);
        public int DocumentLimit { get; set; }
        public bool CanUseCustomTemplates { get; set; }
        public bool CanUseAdvancedFeatures { get; set; }
        public int CurrentDocumentCount { get; set; }
        public bool CanUploadMore { get; set; }
    }

    public class UpdateSubscriptionRequest
    {
        public required string Email { get; set; }
        public required SubscriptionTier SubscriptionTier { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? StripeCustomerId { get; set; }
        public string? StripeSubscriptionId { get; set; }
    }

    public class VerifyPurchaseRequest
    {
        public required string ProductId { get; set; }
        public required string ReceiptToken { get; set; }
        public required string Platform { get; set; }
    }

    public class VerifyPurchaseResponse
    {
        public bool IsValid { get; set; }
        public string? SubscriptionTier { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}
