using System;

namespace WarrancyBackend.DTOs
{
    /// <summary>
    /// Data Transfer Object for fixing a user's placeholder email.
    /// Used when Google federated users have an Entra internal email stored
    /// instead of their real email address.
    /// </summary>
    public class FixEmailDto
    {
        public required string Email { get; set; }
    }
}
