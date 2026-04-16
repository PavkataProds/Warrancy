using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using WarrancyBackend.Services;

namespace WarrancyBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PushController : ControllerBase
    {
        private readonly IPushNotificationService _pushService;
        private readonly ILogger<PushController> _logger;

        public PushController(IPushNotificationService pushService, ILogger<PushController> logger)
        {
            _pushService = pushService;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterDevice([FromBody] DeviceRegistrationRequest request)
        {
            _logger.LogInformation("[PushController] POST /api/push/register - platform: {Platform}, userId: {UserId}, tokenLength: {TokenLength}",
                request.Platform, request.UserId, request.PushToken?.Length ?? 0);

            if (string.IsNullOrWhiteSpace(request.Platform) || string.IsNullOrWhiteSpace(request.PushToken))
            {
                _logger.LogWarning("[PushController] Bad request: missing platform or token");
                return BadRequest(new { error = "Platform and PushToken are required." });
            }

            if (request.UserId == Guid.Empty)
            {
                _logger.LogWarning("[PushController] Bad request: empty userId");
                return BadRequest(new { error = "UserId is required." });
            }

            try
            {
                await _pushService.RegisterDeviceAsync(request.UserId, request.Platform, request.PushToken);
                _logger.LogInformation("[PushController] Device registered successfully for user {UserId} on {Platform}", request.UserId, request.Platform);
                return Ok(new { message = "Device registered successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[PushController] Failed to register device for user {UserId}", request.UserId);
                return StatusCode(500, new { error = "Failed to register device.", detail = ex.Message });
            }
        }

        [HttpDelete("unregister")]
        public async Task<IActionResult> UnregisterDevice([FromQuery] Guid userId)
        {
            _logger.LogInformation("[PushController] DELETE /api/push/unregister - userId: {UserId}", userId);

            if (userId == Guid.Empty)
            {
                return BadRequest(new { error = "UserId is required." });
            }

            await _pushService.UnregisterDeviceAsync(userId);
            return Ok(new { message = "Device unregistered successfully." });
        }

        /// <summary>
        /// Sends a test push notification to the given user.
        /// Usage: POST /api/push/test?userId={guid}
        /// </summary>
        [AllowAnonymous]
        [HttpPost("test")]
        public async Task<IActionResult> TestPush([FromQuery] Guid userId)
        {
            if (userId == Guid.Empty)
                return BadRequest(new { error = "userId query parameter is required." });

            _logger.LogInformation("[PushController] POST /api/push/test -> sending test push to user {UserId}", userId);

            await _pushService.SendPushAsync(
                userId,
                "Push Test",
                "If you see this, push notifications are working!",
                new Dictionary<string, string>
                {
                    { "notificationId", Guid.NewGuid().ToString() },
                    { "type", "Test" }
                });

            return Ok(new { message = $"Test push sent to user {userId}." });
        }

        /// <summary>
        /// Sends a NATIVE (non-template) APNs push to isolate template issues.
        /// Usage: POST /api/push/test-native?userId={guid}
        /// </summary>
        [AllowAnonymous]
        [HttpPost("test-native")]
        public async Task<IActionResult> TestNativePush([FromQuery] Guid userId)
        {
            if (userId == Guid.Empty)
                return BadRequest(new { error = "userId query parameter is required." });

            _logger.LogInformation("[PushController] POST /api/push/test-native -> sending NATIVE push to user {UserId}", userId);

            await _pushService.SendNativePushAsync(
                userId,
                "Native Push Test",
                "If you see this, native APNs push works!");

            return Ok(new { message = $"Native test push sent to user {userId}." });
        }

        /// <summary>
        /// Force-updates the templates on existing installations for a user.
        /// Use this to fix templates without requiring the app to re-register.
        /// Usage: POST /api/push/force-update-templates?userId={guid}
        /// </summary>
        [AllowAnonymous]
        [HttpPost("force-update-templates")]
        public async Task<IActionResult> ForceUpdateTemplates([FromQuery] Guid userId)
        {
            if (userId == Guid.Empty)
                return BadRequest(new { error = "userId query parameter is required." });

            _logger.LogInformation("[PushController] POST /api/push/force-update-templates for user {UserId}", userId);
            var results = await _pushService.ForceUpdateTemplatesAsync(userId);
            return Ok(results);
        }

        /// <summary>
        /// Returns diagnostic info about a user's push notification installations
        /// in Azure Notification Hub. Use this to verify device registration.
        /// Usage: GET /api/push/diagnostics?userId={guid}
        /// </summary>
        [AllowAnonymous]
        [HttpGet("diagnostics")]
        public async Task<IActionResult> Diagnostics([FromQuery] Guid userId)
        {
            if (userId == Guid.Empty)
                return BadRequest(new { error = "userId query parameter is required." });

            _logger.LogInformation("[PushController] GET /api/push/diagnostics for user {UserId}", userId);
            var diagnostics = await _pushService.GetDiagnosticsAsync(userId);
            return Ok(diagnostics);
        }
    }

    public class DeviceRegistrationRequest
    {
        public Guid UserId { get; set; }
        public string Platform { get; set; } = string.Empty;
        public string PushToken { get; set; } = string.Empty;
    }
}
