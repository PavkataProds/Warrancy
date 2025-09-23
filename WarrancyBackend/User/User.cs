namespace WarrancyBackend.User
{
    using WarrancyBackend.Document;
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public required string Email { get; set; }
        public required string Name { get; set; }
        // PasswordHash is only used for local authentication. Null for external providers.
        public string? PasswordHash { get; set; }
        public List<Document> Documents { get; set; } = new List<Document>();

        // External authentication fields
        public string? ExternalProvider { get; set; } // e.g. "Google", "Facebook"
        public string? ExternalProviderId { get; set; } // Provider-specific user ID
        public string? ProfilePictureUrl { get; set; } // Optional: profile picture from provider
    }
}
