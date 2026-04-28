using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Diagnostics;
using WarrancyBackend.Services;

namespace WarrancyBackend.SupportTicket
{
    public class SmtpSupportEmailService : ISupportEmailService
    {
        private readonly SmtpSettings _settings;
        private readonly IBlobStorageService _blobStorage;

        public SmtpSupportEmailService(IConfiguration configuration, IBlobStorageService blobStorage)
        {
            _settings = configuration.GetSection("Smtp").Get<SmtpSettings>()
                        ?? throw new InvalidOperationException("Smtp settings are not configured.");
            _blobStorage = blobStorage;
        }

        public async Task SendTicketNotificationAsync(SupportTicket ticket)
        {
            if (string.IsNullOrWhiteSpace(_settings.ToAddress))
            {
                Debug.WriteLine("[SupportEmail] No ToAddress configured — skipping email.");
                return;
            }

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(_settings.FromAddress, "Warrancy Support"),
                    Subject = $"[Support Ticket] from {ticket.UserName}",
                    IsBodyHtml = false,
                    Body =
                        $"New support ticket received\n" +
                        $"{'='.ToString().PadRight(40, '=')}\n\n" +
                        $"Ticket ID : {ticket.Id}\n" +
                        $"Submitted : {ticket.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC\n\n" +
                        $"User      : {ticket.UserName}\n" +
                        $"Email     : {ticket.UserEmail}\n" +
                        $"Version   : {ticket.AppVersion ?? "unknown"}\n" +
                        $"Platform  : {ticket.Platform ?? "unknown"}\n\n" +
                        $"Message\n" +
                        $"-------\n" +
                        $"{ticket.Message}\n"
                };

                // Reply-To goes directly to the user who submitted the ticket
                message.ReplyToList.Add(new MailAddress(ticket.UserEmail, ticket.UserName));
                message.To.Add(_settings.ToAddress);

                // Attach screenshot directly so it is visible regardless of storage access
                if (!string.IsNullOrEmpty(ticket.ScreenshotUrl))
                {
                    try
                    {
                        var (stream, contentType) = await _blobStorage.DownloadStreamAsync(ticket.ScreenshotUrl);
                        var ext = MimeTypeToExtension(contentType);
                        var attachment = new Attachment(stream, $"screenshot{ext}", contentType);
                        message.Attachments.Add(attachment);
                        Debug.WriteLine($"[SupportEmail] Screenshot attached ({contentType})");
                    }
                    catch (Exception ex)
                    {
                        // Attachment is best-effort — fall back to including the URL
                        Debug.WriteLine($"[SupportEmail] Could not attach screenshot: {ex.Message}");
                        message.Body += $"\nScreenshot URL (attachment failed)\n----------------------------------\n{ticket.ScreenshotUrl}\n";
                    }
                }

                using var smtp = new SmtpClient(_settings.Host, _settings.Port)
                {
                    EnableSsl = _settings.EnableSsl,
                    Credentials = new NetworkCredential(_settings.Username, _settings.Password)
                };

                await smtp.SendMailAsync(message);
                Debug.WriteLine($"[SupportEmail] Ticket {ticket.Id} notification sent to {_settings.ToAddress}");
            }
            catch (Exception ex)
            {
                // Email is best-effort — never fail the ticket submission because of it
                Debug.WriteLine($"[SupportEmail] Failed to send notification: {ex.Message}");
            }
        }

        private static string MimeTypeToExtension(string contentType) => contentType.ToLowerInvariant() switch
        {
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/png"                 => ".png",
            "image/gif"                 => ".gif",
            "image/webp"                => ".webp",
            "image/heic"                => ".heic",
            _                           => ".bin"
        };
    }

    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromAddress { get; set; } = string.Empty;
        public string ToAddress { get; set; } = string.Empty;
    }
}
