using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using WarrancyBackend.Services;

namespace WarrancyBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PushController : ControllerBase
    {
        private readonly IPushNotificationService _pushService;

        public PushController(IPushNotificationService pushService)
        {
            _pushService = pushService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterDevice([FromBody] DeviceRegistrationRequest request)
        {
            Debug.WriteLine($"[Backend] POST /api/push/register — platform: {request.Platform}");

            if (string.IsNullOrWhiteSpace(request.Platform) || string.IsNullOrWhiteSpace(request.PushToken))
            {
                return BadRequest(new { error = "Platform and PushToken are required." });
            }

            if (request.UserId == Guid.Empty)
            {
                return BadRequest(new { error = "UserId is required." });
            }

            await _pushService.RegisterDeviceAsync(request.UserId, request.Platform, request.PushToken);
            return Ok(new { message = "Device registered successfully." });
        }

        [HttpDelete("unregister")]
        public async Task<IActionResult> UnregisterDevice([FromQuery] Guid userId)
        {
            Debug.WriteLine($"[Backend] DELETE /api/push/unregister — userId: {userId}");

            if (userId == Guid.Empty)
            {
                return BadRequest(new { error = "UserId is required." });
            }

            await _pushService.UnregisterDeviceAsync(userId);
            return Ok(new { message = "Device unregistered successfully." });
        }
    }

    public class DeviceRegistrationRequest
    {
        public Guid UserId { get; set; }
        public string Platform { get; set; } = string.Empty;
        public string PushToken { get; set; } = string.Empty;
    }
}
