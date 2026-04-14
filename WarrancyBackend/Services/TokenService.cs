using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WarrancyBackend.Data;
using WarrancyBackend.User;

namespace WarrancyBackend.Services
{
    public record TokenPair(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt);

    public class TokenService
    {
        private readonly WarrancyDbContext _db;
        private readonly IConfiguration _config;
        private readonly ILogger<TokenService> _logger;

        // Backend JWT settings
        private const int AccessTokenLifetimeMinutes = 60;       // 1 hour
        private const int RefreshTokenLifetimeDays = 365;        // 1 year

        public TokenService(WarrancyDbContext db, IConfiguration config, ILogger<TokenService> logger)
        {
            _db = db;
            _config = config;
            _logger = logger;
        }

        /// <summary>
        /// Issues a new backend access+refresh token pair for the given user.
        /// The access token is a self-contained JWT signed by this backend.
        /// The refresh token is a cryptographically random opaque string; only
        /// its SHA-256 hash is persisted in the database.
        /// </summary>
        public async Task<TokenPair> IssueTokenPairAsync(Guid userId, string? deviceInfo = null)
        {
            var accessToken = GenerateAccessToken(userId);
            var (rawRefreshToken, tokenHash) = GenerateRefreshToken();

            var refreshEntity = new RefreshToken
            {
                UserId = userId,
                TokenHash = tokenHash,
                ExpiresAt = DateTime.UtcNow.AddDays(RefreshTokenLifetimeDays),
                DeviceInfo = deviceInfo
            };

            _db.RefreshTokens.Add(refreshEntity);
            await _db.SaveChangesAsync();

            _logger.LogInformation("[TokenService] Issued token pair for user {UserId}, expires {ExpiresAt:u}",
                userId, refreshEntity.ExpiresAt);

            var expiresAt = DateTime.UtcNow.AddMinutes(AccessTokenLifetimeMinutes);
            return new TokenPair(accessToken, rawRefreshToken, expiresAt);
        }

        /// <summary>
        /// Validates the refresh token and issues a new token pair.
        /// The used refresh token is revoked (rotation) to prevent replay attacks.
        /// </summary>
        public async Task<TokenPair?> RefreshAsync(string rawRefreshToken, string? deviceInfo = null)
        {
            var hash = HashToken(rawRefreshToken);

            var token = await _db.RefreshTokens
                .FirstOrDefaultAsync(r => r.TokenHash == hash);

            if (token == null)
            {
                _logger.LogWarning("[TokenService] Refresh token not found");
                return null;
            }

            if (token.RevokedAt != null)
            {
                _logger.LogWarning("[TokenService] Refresh token {Id} was already revoked at {RevokedAt:u}",
                    token.Id, token.RevokedAt);
                return null;
            }

            if (token.ExpiresAt <= DateTime.UtcNow)
            {
                _logger.LogWarning("[TokenService] Refresh token {Id} expired at {ExpiresAt:u}",
                    token.Id, token.ExpiresAt);
                return null;
            }

            // Revoke the old token (rotation)
            token.RevokedAt = DateTime.UtcNow;

            // Issue new pair
            var newPair = await IssueTokenPairAsync(token.UserId, deviceInfo);
            return newPair;
        }

        /// <summary>
        /// Revokes all refresh tokens for the given user (sign-out).
        /// </summary>
        public async Task RevokeAllAsync(Guid userId)
        {
            var activeTokens = await _db.RefreshTokens
                .Where(r => r.UserId == userId && r.RevokedAt == null)
                .ToListAsync();

            foreach (var t in activeTokens)
                t.RevokedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            _logger.LogInformation("[TokenService] Revoked {Count} refresh tokens for user {UserId}",
                activeTokens.Count, userId);
        }

        /// <summary>
        /// Validates a backend-issued access token and returns the user ID, or null.
        /// </summary>
        public Guid? ValidateAccessToken(string token)
        {
            var key = GetSigningKey();
            var handler = new JwtSecurityTokenHandler();

            try
            {
                var principal = handler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = GetIssuer(),
                    ValidateAudience = true,
                    ValidAudience = GetAudience(),
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ClockSkew = TimeSpan.FromMinutes(2)
                }, out _);

                var sub = principal.FindFirst("sub")?.Value
                          ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

                return Guid.TryParse(sub, out var userId) ? userId : null;
            }
            catch
            {
                return null;
            }
        }

        // ── Private helpers ──────────────────────────────────────────────

        private string GenerateAccessToken(Guid userId)
        {
            var key = GetSigningKey();
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Iat,
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                    ClaimValueTypes.Integer64),
                // Mark this as a backend-issued token so middleware can distinguish it
                new Claim("token_source", "warrancy_backend")
            };

            var token = new JwtSecurityToken(
                issuer: GetIssuer(),
                audience: GetAudience(),
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(AccessTokenLifetimeMinutes),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static (string raw, string hash) GenerateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);
            var raw = Convert.ToBase64String(bytes);
            return (raw, HashToken(raw));
        }

        private static string HashToken(string raw)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private SymmetricSecurityKey GetSigningKey()
        {
            var secret = _config["Jwt:Secret"]
                ?? throw new InvalidOperationException(
                    "Jwt:Secret is not configured. Add a 256-bit secret to appsettings or environment.");
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        }

        private string GetIssuer() => _config["Jwt:Issuer"] ?? "warrancy-backend";
        private string GetAudience() => _config["Jwt:Audience"] ?? "warrancy-app";
    }
}
