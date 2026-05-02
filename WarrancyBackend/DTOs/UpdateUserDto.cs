using System;

namespace WarrancyBackend.DTOs
{
    /// <summary>
    /// Data Transfer Object for updating user profile information.
    /// Contains only fields that can be modified by the user.
    /// Email is intentionally excluded as it's managed by the identity provider.
    /// </summary>
    public class UpdateUserDto
    {
        public Guid Id { get; set; }
        public string? Name { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public bool? HasSeenTutorial { get; set; }
        // Email is intentionally NOT included - it's immutable and managed by identity provider
    }
}
