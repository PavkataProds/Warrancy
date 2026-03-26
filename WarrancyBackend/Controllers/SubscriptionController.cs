using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Repositories;
using WarrancyBackend.Services;
using WarrancyBackend.User;
using System.Security.Claims;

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
}
