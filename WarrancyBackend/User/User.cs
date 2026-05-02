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
        
        // Subscription/Premium fields
        public SubscriptionTier SubscriptionTier { get; set; } = SubscriptionTier.Free;
        public DateTime? SubscriptionExpiresAt { get; set; } // Null = lifetime or free
        public string? StripeCustomerId { get; set; } // For payment integration
        public string? StripeSubscriptionId { get; set; } // For managing subscriptions
        
        // Onboarding
        public bool HasSeenTutorial { get; set; } = false;

        // Storage tracking — cached running total of bytes stored in blob storage
        public long StorageUsedBytes { get; set; } = 0;
        
        // Timestamps
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        // Computed property: Check if subscription is currently active
        public bool IsSubscriptionActive => SubscriptionTier != SubscriptionTier.Free && 
            (SubscriptionExpiresAt == null || SubscriptionExpiresAt > DateTime.UtcNow);
    }
    
    public enum SubscriptionTier
    {
        Free = 0,
        Premium = 1,
        Enterprise = 2
    }
}
