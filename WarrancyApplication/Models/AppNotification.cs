using System;
using System.Text.Json.Serialization;

namespace WarrancyApplication.Models
{
    public class AppNotification
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public NotificationType Type { get; set; }
        public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
        public required string Title { get; set; }
        public required string Message { get; set; }
        public Guid? RelatedDocumentId { get; set; }
        public string? DocumentImageUrl { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReadAt { get; set; }
        public DateTime? ExpiresAt { get; set; }

        /// <summary>
        /// Returns the DocumentIcons.xaml ControlTemplate resource key for the type-appropriate icon,
        /// or null for SystemAnnouncement (which uses bell.png).
        /// </summary>
        [JsonIgnore]
        public string? DocumentIconTemplateKey => Type switch
        {
            NotificationType.WarrantyExpiring or
            NotificationType.WarrantyExpired          => "WarrantyIconTemplate",
            NotificationType.CertificateExpiring or
            NotificationType.CertificateExpired       => "CertificateIconTemplate",
            NotificationType.ContractEnding or
            NotificationType.ContractExpired          => "ContractIconTemplate",
            NotificationType.InvoiceDue               => "InvoiceIconTemplate",
            NotificationType.DocumentUploaded or
            NotificationType.SubscriptionExpiring     => "SimpleFileDocumentIconTemplate",
            _                                         => null   // SystemAnnouncement
        };

        [JsonIgnore]
        public Color AccentColor => Type switch
        {
            NotificationType.WarrantyExpiring or
            NotificationType.CertificateExpiring or
            NotificationType.ContractEnding or
            NotificationType.SubscriptionExpiring => Priority switch
            {
                NotificationPriority.Urgent => Color.FromArgb("#ef4444"),
                NotificationPriority.High => Color.FromArgb("#f97316"),
                _ => Color.FromArgb("#a78bfa")
            },
            NotificationType.WarrantyExpired or
            NotificationType.CertificateExpired or
            NotificationType.ContractExpired => Color.FromArgb("#ef4444"),
            NotificationType.InvoiceDue => Color.FromArgb("#f97316"),
            NotificationType.DocumentUploaded => Color.FromArgb("#60a5fa"),
            NotificationType.SystemAnnouncement => Color.FromArgb("#3b82f6"),
            _ => Color.FromArgb("#818cf8")
        };

        [JsonIgnore]
        public string TimeAgo
        {
            get
            {
                var diff = DateTime.UtcNow - CreatedAt;
                if (diff.TotalMinutes < 1) return "Just now";
                if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} min ago";
                if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
                if (diff.TotalDays < 7) return $"{(int)diff.TotalDays}d ago";
                if (diff.TotalDays < 30) return $"{(int)(diff.TotalDays / 7)}w ago";
                return CreatedAt.ToString("MMM d");
            }
        }

        [JsonIgnore]
        public double UnreadOpacity => IsRead ? 0.0 : 1.0;
    }
}
