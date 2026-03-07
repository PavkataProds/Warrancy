namespace WarrancyBackend.Notification
{
    using System;
    using System.ComponentModel.DataAnnotations.Schema;

    public class Notification
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public NotificationType Type { get; set; }
        public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
        public required string Title { get; set; }
        public required string Message { get; set; }
        public Guid? RelatedDocumentId { get; set; }
        /// <summary>Enriched at query time from the related document — never stored in or read from the DB.</summary>
        [NotMapped]
        public string? DocumentImageUrl { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReadAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}
