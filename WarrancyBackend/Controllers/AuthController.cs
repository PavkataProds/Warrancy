using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using WarrancyBackend.Repositories;
using WarrancyBackend.Services;
using UserModel = WarrancyBackend.User.User;

namespace WarrancyBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly TokenService _tokenService;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<AuthController> _logger;

        // Cached Apple OIDC configuration (signing keys rotate infrequently).
        private static readonly ConfigurationManager<OpenIdConnectConfiguration> _appleConfigManager =
            new ConfigurationManager<OpenIdConnectConfiguration>(
                "https://appleid.apple.com/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever { RequireHttps = true });

        public AuthController(
            TokenService tokenService,
            IUserRepository userRepository,
            ILogger<AuthController> logger)
        {
            _tokenService   = tokenService;
            _userRepository = userRepository;
            _logger         = logger;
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

        // ── Apple Sign In ────────────────────────────────────────────────────────

        /// <summary>
        /// Validates a native Apple identity token and issues backend-signed long-lived tokens.
        /// This endpoint does NOT require an existing Entra session — it is a direct Apple â†' backend flow.
        /// On first call the user is created in the DB; subsequent calls return stored profile data.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("exchange-apple")]
        public async Task<IActionResult> ExchangeApple([FromBody] AppleExchangeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.IdentityToken))
                return BadRequest(new { error = "identity_token is required" });

            var (valid, appleSub, tokenEmail) = await ValidateAppleTokenAsync(request.IdentityToken);
            if (!valid || string.IsNullOrEmpty(appleSub))
            {
                _logger.LogWarning("[Auth] Apple exchange: identity token validation failed");
                return Unauthorized(new { error = "invalid_apple_token" });
            }

            // Derive a stable, deterministic Guid from Apple's opaque user identifier
            var userId = DeterministicGuid(appleSub);

            // Best-effort email: prefer the one in the token, then the one the app sent
            var email = tokenEmail ?? request.Email ?? $"{appleSub}@privaterelay.appleid.com";

            // Name is only provided by Apple on the very first authorisation
            var name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();

            // Upsert user in DB
            // Lookup order:
            //   1. By Apple-derived GUID (returning Apple user)
            //   2. By email (account linking: same email as an existing Google/Entra account)
            //   3. Create new user
            var existingUser = await _userRepository.GetByIdAsync(userId);

            if (existingUser == null && !string.IsNullOrEmpty(email))
                existingUser = await _userRepository.GetByEmailAsync(email);

            if (existingUser == null)
            {
                var newUser = new UserModel
                {
                    Id                 = userId,
                    Email              = email,
                    Name               = name ?? "Apple User",
                    ExternalProvider   = "Apple",
                    ExternalProviderId = appleSub,
                    CreatedAt          = DateTime.UtcNow,
                    UpdatedAt          = DateTime.UtcNow,
                };
                await _userRepository.AddAsync(newUser);
                _logger.LogInformation("[Auth] Apple exchange: created user {UserId} ({Email})", userId, email);

                // Use the new user's ID going forward
                userId = newUser.Id;
            }
            else
            {
                // Reuse the existing account (email match or returning Apple user)
                userId = existingUser.Id;
                email  = existingUser.Email;
                name   = existingUser.Name;
                _logger.LogInformation("[Auth] Apple exchange: linked to existing user {UserId} ({Email})", userId, email);
            }

            var pair = await _tokenService.IssueTokenPairAsync(userId, request.DeviceInfo);

            return Ok(new AppleExchangeResponse
            {
                AccessToken  = pair.AccessToken,
                RefreshToken = pair.RefreshToken,
                ExpiresAt    = pair.AccessTokenExpiresAt,
                UserId       = userId.ToString(),
                Email        = email,
                Name         = name ?? "Apple User",
            });
        }

        private async Task<(bool Valid, string? Sub, string? Email)> ValidateAppleTokenAsync(
            string identityToken)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var config = await _appleConfigManager.GetConfigurationAsync(cts.Token);

                var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
                var validationParams = new TokenValidationParameters
                {
                    ValidateIssuer           = true,
                    ValidIssuer              = "https://appleid.apple.com",
                    ValidateAudience         = true,
                    ValidAudience            = "com.warrancy.mobile", // App Bundle ID
                    ValidateLifetime         = true,
                    IssuerSigningKeys         = config.SigningKeys,
                    ValidateIssuerSigningKey = true,
                    ClockSkew                = TimeSpan.FromMinutes(5),
                };

                var principal = handler.ValidateToken(identityToken, validationParams, out _);
                var sub   = principal.FindFirst("sub")?.Value;
                var email = principal.FindFirst("email")?.Value;

                return (true, sub, email);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[Auth] Apple token validation failed: {Message}", ex.Message);
                return (false, null, null);
            }
        }

        // ── Google Sign-In exchange ───────────────────────────────────────

        /// <summary>
        /// Validates a Google ID token and issues backend access + refresh tokens.
        /// Mirrors the Apple exchange flow.
        /// </summary>
        [HttpPost("exchange-google")]
        public async Task<IActionResult> ExchangeGoogle([FromBody] GoogleExchangeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.IdToken))
                return BadRequest(new { error = "id_token is required" });

            var (valid, googleSub, tokenEmail) = await ValidateGoogleTokenAsync(request.IdToken);
            if (!valid || string.IsNullOrEmpty(googleSub))
            {
                _logger.LogWarning("[Auth] Google exchange: invalid id_token");
                return Unauthorized(new { error = "Invalid Google id_token" });
            }

            var userId = DeterministicGuid(googleSub);
            var email  = tokenEmail ?? request.Email ?? $"{googleSub}@google.com";
            var name   = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();

            // Upsert: look up by Google-derived GUID, then by email (account linking), then create
            var existingUser = await _userRepository.GetByIdAsync(userId);

            if (existingUser == null && !string.IsNullOrEmpty(email))
                existingUser = await _userRepository.GetByEmailAsync(email);

            if (existingUser == null)
            {
                var newUser = new UserModel
                {
                    Id                 = userId,
                    Email              = email,
                    Name               = name ?? "Google User",
                    ExternalProvider   = "Google",
                    ExternalProviderId = googleSub,
                    CreatedAt          = DateTime.UtcNow,
                    UpdatedAt          = DateTime.UtcNow,
                };
                await _userRepository.AddAsync(newUser);
                _logger.LogInformation("[Auth] Google exchange: created user {UserId} ({Email})", userId, email);
                userId = newUser.Id;
            }
            else
            {
                userId = existingUser.Id;
                email  = existingUser.Email;
                name   = existingUser.Name;
                _logger.LogInformation("[Auth] Google exchange: linked to existing user {UserId} ({Email})", userId, email);
            }

            var pair = await _tokenService.IssueTokenPairAsync(userId, request.DeviceInfo);

            return Ok(new GoogleExchangeResponse
            {
                AccessToken  = pair.AccessToken,
                RefreshToken = pair.RefreshToken,
                ExpiresAt    = pair.AccessTokenExpiresAt,
                UserId       = userId.ToString(),
                Email        = email,
                Name         = name ?? "Google User",
            });
        }

        private async Task<(bool Valid, string? Sub, string? Email)> ValidateGoogleTokenAsync(string idToken)
        {
            try
            {
                using var http = new HttpClient();
                var response = await http.GetAsync(
                    $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}");

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("[Auth] Google tokeninfo returned {Status}", response.StatusCode);
                    return (false, null, null);
                }

                var json = await response.Content.ReadAsStringAsync();
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                // Verify the token was issued for our app's client IDs
                var aud = root.TryGetProperty("aud", out var audProp) ? audProp.GetString() : null;
                var validAudiences = new[]
                {
                    "322986091117-2v138pd6qqoko2vm8plkut3rtjadfbo8.apps.googleusercontent.com", // Desktop app (used for token exchange)
                    "322986091117-53hlp9ii7ncvmlcdpfu32lkfmkbfn63n.apps.googleusercontent.com", // Android
                    "322986091117-h4oheaclsjcc875g9gtnmfutt2rutj0l.apps.googleusercontent.com", // iOS
                };
                if (aud == null || !validAudiences.Contains(aud))
                {
                    _logger.LogWarning("[Auth] Google tokeninfo audience mismatch: {Aud}", aud);
                    return (false, null, null);
                }

                var sub   = root.TryGetProperty("sub",   out var subProp)   ? subProp.GetString()   : null;
                var email = root.TryGetProperty("email", out var emailProp)  ? emailProp.GetString() : null;

                return (!string.IsNullOrEmpty(sub), sub, email);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[Auth] Google token validation failed: {Message}", ex.Message);
                return (false, null, null);
            }
        }

        // ── DTOs ─────────────────────────────────────────────────────────

        public class ExchangeRequest
        {
            public string? DeviceInfo { get; set; }
        }

        public class RefreshRequest
        {
            public string RefreshToken { get; set; } = "";
            public string? DeviceInfo  { get; set; }
        }

        public class ExchangeResponse
        {
            public string   AccessToken  { get; set; } = "";
            public string   RefreshToken { get; set; } = "";
            public DateTime ExpiresAt    { get; set; }
        }

        public class AppleExchangeRequest
        {
            public string  IdentityToken { get; set; } = "";
            public string? Email         { get; set; }
            public string? Name          { get; set; }
            public string? DeviceInfo    { get; set; }
        }

        public class AppleExchangeResponse : ExchangeResponse
        {
            public string UserId { get; set; } = "";
            public string Email  { get; set; } = "";
            public string Name   { get; set; } = "";
        }

        public class GoogleExchangeRequest
        {
            public string  IdToken    { get; set; } = "";
            public string? Email      { get; set; }
            public string? Name       { get; set; }
            public string? DeviceInfo { get; set; }
        }

        public class GoogleExchangeResponse : ExchangeResponse
        {
            public string UserId { get; set; } = "";
            public string Email  { get; set; } = "";
            public string Name   { get; set; } = "";
        }
    }
}
