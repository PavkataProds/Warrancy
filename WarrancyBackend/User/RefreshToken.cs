namespace WarrancyBackend.User
{
    /// <summary>
    /// Backend-issued refresh token. These are long-lived (365 days) and fully
    /// controlled by our backend — independent of Microsoft Entra / CIAM session
    /// lifetime. Only the SHA-256 hash of the token value is stored in the DB;
    /// the raw token is returned to the client once and never persisted.
    /// </summary>
    public class RefreshToken
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>User who owns this refresh token.</summary>
        public Guid UserId { get; set; }

        /// <summary>SHA-256 hash of the opaque token value sent to the client.</summary>
        public required string TokenHash { get; set; }

        /// <summary>Absolute expiration (UTC). Default: 365 days from issuance.</summary>
        public DateTime ExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Set when the token is explicitly revoked (sign-out).</summary>
        public DateTime? RevokedAt { get; set; }

        /// <summary>Device/platform hint for diagnostics (e.g. "iOS", "Android").</summary>
        public string? DeviceInfo { get; set; }

        public bool IsActive => RevokedAt == null && ExpiresAt > DateTime.UtcNow;
    }
}
