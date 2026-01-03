namespace WarrancyBackend.User
{
    /// <summary>
    /// Extension methods for User subscription/premium features
    /// </summary>
    public static class UserSubscriptionExtensions
    {
        // Feature limits for different tiers
        // Storage limits: Modern photos (2-8MB), Ultra HD (10-20MB), PDFs (1-5MB)
        private const int FREE_STORAGE_LIMIT_MB = 500;      // ~50-100 photos/documents
        private const int PREMIUM_STORAGE_LIMIT_MB = 5120;  // 5GB - ~500-1000 photos
        private const int ENTERPRISE_STORAGE_LIMIT_MB = -1; // Unlimited
        
        // Document limits: Creating documents is high-effort, most users have 20-50 warranties
        private const int FREE_DOCUMENT_LIMIT = 5;         // Perfect for casual users (phone, laptop, TV, etc.)
        private const int PREMIUM_DOCUMENT_LIMIT = 150;     // Power users with many gadgets/contracts
        private const int ENTERPRISE_DOCUMENT_LIMIT = -1;   // Unlimited (businesses, families)
        
        /// <summary>
        /// Check if user is on free tier
        /// </summary>
        public static bool IsFreeUser(this User user)
        {
            return user.SubscriptionTier == SubscriptionTier.Free;
        }
        
        /// <summary>
        /// Check if user is premium (active subscription)
        /// </summary>
        public static bool IsPremiumUser(this User user)
        {
            return user.SubscriptionTier == SubscriptionTier.Premium && user.IsSubscriptionActive;
        }
        
        /// <summary>
        /// Check if user is enterprise (active subscription)
        /// </summary>
        public static bool IsEnterpriseUser(this User user)
        {
            return user.SubscriptionTier == SubscriptionTier.Enterprise && user.IsSubscriptionActive;
        }
        
        /// <summary>
        /// Check if user has any active paid subscription
        /// </summary>
        public static bool HasActiveSubscription(this User user)
        {
            return user.SubscriptionTier != SubscriptionTier.Free && user.IsSubscriptionActive;
        }
        
        /// <summary>
        /// Get storage limit in MB for user's tier
        /// </summary>
        public static int GetStorageLimitMB(this User user)
        {
            if (!user.HasActiveSubscription())
                return FREE_STORAGE_LIMIT_MB;
                
            return user.SubscriptionTier switch
            {
                SubscriptionTier.Premium => PREMIUM_STORAGE_LIMIT_MB,
                SubscriptionTier.Enterprise => ENTERPRISE_STORAGE_LIMIT_MB,
                _ => FREE_STORAGE_LIMIT_MB
            };
        }
        
        /// <summary>
        /// Get document limit for user's tier (-1 = unlimited)
        /// </summary>
        public static int GetDocumentLimit(this User user)
        {
            if (!user.HasActiveSubscription())
                return FREE_DOCUMENT_LIMIT;
                
            return user.SubscriptionTier switch
            {
                SubscriptionTier.Premium => PREMIUM_DOCUMENT_LIMIT,
                SubscriptionTier.Enterprise => ENTERPRISE_DOCUMENT_LIMIT,
                _ => FREE_DOCUMENT_LIMIT
            };
        }
        
        /// <summary>
        /// Check if user can upload more documents
        /// </summary>
        public static bool CanUploadMoreDocuments(this User user)
        {
            var limit = user.GetDocumentLimit();
            if (limit == -1) return true; // Unlimited
            
            var currentCount = user.Documents?.Count ?? 0;
            return currentCount < limit;
        }
        
        /// <summary>
        /// Check if user can access custom templates
        /// </summary>
        public static bool CanUseCustomTemplates(this User user)
        {
            return user.HasActiveSubscription();
        }
        
        /// <summary>
        /// Check if user can access advanced features (analytics, API access, etc.)
        /// </summary>
        public static bool CanUseAdvancedFeatures(this User user)
        {
            return user.IsEnterpriseUser();
        }
        
        /// <summary>
        /// Get days remaining in subscription (null if expired or free)
        /// </summary>
        public static int? GetSubscriptionDaysRemaining(this User user)
        {
            if (user.SubscriptionTier == SubscriptionTier.Free || user.SubscriptionExpiresAt == null)
                return null;
                
            if (user.SubscriptionExpiresAt <= DateTime.UtcNow)
                return 0; // Expired
                
            return (int)(user.SubscriptionExpiresAt.Value - DateTime.UtcNow).TotalDays;
        }
        
        /// <summary>
        /// Check if subscription is expiring soon (within 7 days)
        /// </summary>
        public static bool IsSubscriptionExpiringSoon(this User user)
        {
            var daysRemaining = user.GetSubscriptionDaysRemaining();
            return daysRemaining.HasValue && daysRemaining.Value <= 7 && daysRemaining.Value > 0;
        }
    }
}
