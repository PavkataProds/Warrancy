namespace WarrancyBackend.User
{
    using WarrancyBackend.Document;
    
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public required string Email { get; set; }
        public required string Name { get; set; }
        
        // Collection of documents owned by this user
        public List<Document> Documents { get; set; } = new List<Document>();

        // External authentication fields (Microsoft Entra ID)
        public string? ExternalProvider { get; set; } // e.g., "EntraId", "google.com"
        public string? ExternalProviderId { get; set; } // Provider-specific user ID (oid claim)
        public string? ProfilePictureUrl { get; set; } // Profile picture from provider
        
        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
