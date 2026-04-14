using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.Services;

namespace WarrancyBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly TokenService _tokenService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(TokenService tokenService, ILogger<AuthController> logger)
        {
            _tokenService = tokenService;
            _logger = logger;
        }

        /// <summary>
        /// Exchange the Entra CIAM access token for long-lived backend tokens.
        /// Called once after MSAL interactive login succeeds.
        /// The request must be authenticated via the existing Entra JWT bearer.
        /// </summary>
        [Authorize]
        [HttpPost("exchange")]
        public async Task<IActionResult> Exchange([FromBody] ExchangeRequest? request)
        {
            // The user is already authenticated via Entra JWT — extract their user ID
            // using the same logic as UserSyncMiddleware.
            var oid = User.FindFirst("oid")?.Value;
            var sub = User.FindFirst("sub")?.Value
                      ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            Guid userId;
            if (!string.IsNullOrEmpty(oid) && Guid.TryParse(oid, out userId))
            {
                // Standard Entra user
            }
            else if (!string.IsNullOrEmpty(sub))
            {
                if (!Guid.TryParse(sub, out userId))
                {
                    // Apple federated — deterministic GUID from sub
                    userId = DeterministicGuid(sub);
                }
            }
            else
            {
                _logger.LogWarning("[Auth] Exchange: no oid or sub claim found");
                return Unauthorized(new { error = "Missing identity claims" });
            }

            var pair = await _tokenService.IssueTokenPairAsync(userId, request?.DeviceInfo);

            _logger.LogInformation("[Auth] Token exchange successful for user {UserId}", userId);

            return Ok(new ExchangeResponse
            {
                AccessToken = pair.AccessToken,
                RefreshToken = pair.RefreshToken,
                ExpiresAt = pair.AccessTokenExpiresAt
            });
        }

        /// <summary>
        /// Refresh: exchange a backend refresh token for a new token pair.
        /// No Entra token needed — the refresh token is self-sufficient.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest(new { error = "refresh_token is required" });

            var pair = await _tokenService.RefreshAsync(request.RefreshToken, request.DeviceInfo);
            if (pair == null)
            {
                _logger.LogWarning("[Auth] Refresh failed — invalid or expired refresh token");
                return Unauthorized(new { error = "invalid_refresh_token" });
            }

            return Ok(new ExchangeResponse
            {
                AccessToken = pair.AccessToken,
                RefreshToken = pair.RefreshToken,
                ExpiresAt = pair.AccessTokenExpiresAt
            });
        }

        /// <summary>
        /// Revoke all refresh tokens for the current user (sign-out).
        /// Accepts either backend or Entra token.
        /// </summary>
        [Authorize]
        [HttpPost("revoke")]
        public async Task<IActionResult> Revoke()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            await _tokenService.RevokeAllAsync(userId.Value);
            return NoContent();
        }

        private Guid? GetUserIdFromClaims()
        {
            // Backend tokens use "sub" with the GUID directly
            var sub = User.FindFirst("sub")?.Value
                      ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var oid = User.FindFirst("oid")?.Value;

            if (!string.IsNullOrEmpty(oid) && Guid.TryParse(oid, out var oidGuid))
                return oidGuid;
            if (!string.IsNullOrEmpty(sub) && Guid.TryParse(sub, out var subGuid))
                return subGuid;
            if (!string.IsNullOrEmpty(sub))
                return DeterministicGuid(sub);
            return null;
        }

        private static Guid DeterministicGuid(string input)
        {
            var hash = System.Security.Cryptography.MD5.HashData(
                System.Text.Encoding.UTF8.GetBytes(input));
            return new Guid(hash);
        }

        // ── DTOs ─────────────────────────────────────────────────────────

        public class ExchangeRequest
        {
            public string? DeviceInfo { get; set; }
        }

        public class RefreshRequest
        {
            public string RefreshToken { get; set; } = "";
            public string? DeviceInfo { get; set; }
        }

        public class ExchangeResponse
        {
            public string AccessToken { get; set; } = "";
            public string RefreshToken { get; set; } = "";
            public DateTime ExpiresAt { get; set; }
        }
    }
}
