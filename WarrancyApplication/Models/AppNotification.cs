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
                var loc = WarrancyApplication.Services.LocalizationService.Instance;
                var diff = DateTime.UtcNow - CreatedAt;
                if (diff.TotalMinutes < 1) return loc["Time_JustNow"];
                if (diff.TotalMinutes < 60) return loc.Get("Time_MinuteAgo", (int)diff.TotalMinutes);
                if (diff.TotalHours < 24) return loc.Get("Time_HourAgo", (int)diff.TotalHours);
                if (diff.TotalDays < 7) return loc.Get("Time_DayAgo", (int)diff.TotalDays);
                if (diff.TotalDays < 30) return loc.Get("Time_WeekAgo", (int)(diff.TotalDays / 7));
                return CreatedAt.ToString("dd.MM");
            }
        }

        [JsonIgnore]
        public double UnreadOpacity => IsRead ? 0.0 : 1.0;

        [JsonIgnore]
        public string LocalizedTitle
        {
            get
            {
                var loc = WarrancyApplication.Services.LocalizationService.Instance;
                // Try to extract days from title (e.g. "Warranty Expiring in 3 Days")
                int? days = null;
                var m = System.Text.RegularExpressions.Regex.Match(Title ?? "", @"in (\d+) Day");
                if (m.Success && int.TryParse(m.Groups[1].Value, out var d)) days = d;
                var dayWord = days == 1 ? loc["Notif_Day"] : loc["Notif_Days"];

                return Type switch
                {
                    NotificationType.WarrantyExpiring when days.HasValue =>
                        loc.Get("Notif_Title_WarrantyExpiring", days.Value, dayWord),
                    NotificationType.WarrantyExpired =>
                        loc["Notif_Title_WarrantyExpired"],
                    NotificationType.CertificateExpiring when days.HasValue =>
                        loc.Get("Notif_Title_CertificateExpiring", days.Value, dayWord),
                    NotificationType.CertificateExpired =>
                        loc["Notif_Title_CertificateExpired"],
                    NotificationType.ContractEnding when days.HasValue =>
                        loc.Get("Notif_Title_ContractExpiring", days.Value, dayWord),
                    NotificationType.ContractExpired =>
                        loc["Notif_Title_ContractExpired"],
                    NotificationType.InvoiceDue when days.HasValue =>
                        loc.Get("Notif_Title_InvoiceDue", days.Value, dayWord),
                    NotificationType.SubscriptionExpiring when days.HasValue =>
                        loc.Get("Notif_Title_SubscriptionExpiring", days.Value, dayWord),
                    _ => Title
                };
            }
        }

        [JsonIgnore]
        public string LocalizedMessage
        {
            get
            {
                var loc = WarrancyApplication.Services.LocalizationService.Instance;
                var raw = Message?.Replace(". Consider renewal options.", "")
                                  .Replace(" Consider renewal options.", "") ?? "";

                // Extract document name from first quoted string in message
                var nameMatch = System.Text.RegularExpressions.Regex.Match(raw, "\"([^\"]+)\"");
                var docName = nameMatch.Success ? nameMatch.Groups[1].Value : null;

                // Extract days from message
                int? days = null;
                var daysMatch = System.Text.RegularExpressions.Regex.Match(
                    raw, @"expires? in (\d+) day|due in (\d+) day", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (daysMatch.Success)
                {
                    var g = daysMatch.Groups[1].Success ? daysMatch.Groups[1].Value : daysMatch.Groups[2].Value;
                    if (int.TryParse(g, out var d)) days = d;
                }
                var dayWord = days == 1 ? loc["Notif_Day"] : loc["Notif_Days"];

                return Type switch
                {
                    NotificationType.WarrantyExpiring when days.HasValue && docName != null =>
                        loc.Get("Notif_Body_WarrantyExpiring", docName, days.Value, dayWord),
                    NotificationType.WarrantyExpired when docName != null =>
                        loc.Get("Notif_Body_WarrantyExpired", docName),
                    NotificationType.CertificateExpiring when days.HasValue && docName != null =>
                        loc.Get("Notif_Body_CertificateExpiring", docName, days.Value, dayWord),
                    NotificationType.CertificateExpired when docName != null =>
                        loc.Get("Notif_Body_CertificateExpired", docName),
                    NotificationType.ContractEnding when days.HasValue && docName != null =>
                        loc.Get("Notif_Body_ContractExpiring", docName, days.Value, dayWord),
                    NotificationType.ContractExpired when docName != null =>
                        loc.Get("Notif_Body_ContractExpired", docName),
                    NotificationType.InvoiceDue when days.HasValue && docName != null =>
                        loc.Get("Notif_Body_InvoiceDue", docName, days.Value, dayWord),
                    NotificationType.SubscriptionExpiring when days.HasValue =>
                        loc.Get("Notif_Body_SubscriptionExpiring", days.Value, dayWord),
                    _ => raw
                };
            }
        }
    }
}
