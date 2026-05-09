using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarrancyBackend.SupportTicket; // SmtpSettings

namespace WarrancyBackend.Controllers
{
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    public class ContactController : ControllerBase
    {
        // 10-minute cooldown per IP to prevent spam
        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(10);
        private static readonly ConcurrentDictionary<string, DateTime> _lastSubmission = new();

        private static readonly string[] AllowedImageTypes = ["image/jpeg", "image/jpg", "image/png", "image/webp"];
        private const long MaxScreenshotSize = 5 * 1024 * 1024; // 5 MB

        private readonly IConfiguration _configuration;
        private readonly ILogger<ContactController> _logger;

        public ContactController(IConfiguration configuration, ILogger<ContactController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Public endpoint for the Warrancy website contact form.
        /// Accepts multipart/form-data and forwards the message via SMTP.
        /// Enforces a 10-minute cooldown per IP address.
        /// </summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Submit(
            [FromForm] string name,
            [FromForm] string email,
            [FromForm] string category,
            [FromForm] string message,
            IFormFile? screenshot)
        {
            // --- Rate limit by IP ---
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (_lastSubmission.TryGetValue(ip, out var last))
            {
                var elapsed = DateTime.UtcNow - last;
                if (elapsed < Cooldown)
                {
                    var remaining = (int)Math.Ceiling((Cooldown - elapsed).TotalSeconds);
                    _logger.LogInformation("[Contact] Rate-limited IP {IP}. Remaining: {Seconds}s", ip, remaining);
                    return StatusCode(429, new { remainingSeconds = remaining });
                }
            }

            // --- Validate inputs ---
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
                return BadRequest("Name, email, and message are required.");

            if (message.Length > 500)
                return BadRequest("Message must be 500 characters or less.");

            if (!email.Contains('@'))
                return BadRequest("Invalid email address.");

            if (screenshot != null)
            {
                if (screenshot.Length > MaxScreenshotSize)
                    return BadRequest("Screenshot exceeds 5 MB limit.");
                if (!AllowedImageTypes.Contains(screenshot.ContentType.ToLowerInvariant()))
                    return BadRequest("Invalid image type. JPEG, PNG, and WebP are allowed.");
            }

            // --- Mark cooldown immediately to prevent concurrent spam ---
            _lastSubmission[ip] = DateTime.UtcNow;

            // --- Load SMTP settings ---
            var smtpSettings = _configuration.GetSection("Smtp").Get<SmtpSettings>();
            if (smtpSettings == null || string.IsNullOrEmpty(smtpSettings.Host))
            {
                _logger.LogWarning("[Contact] SMTP not configured — email skipped. Message from {Name} <{Email}>", name, email);
                return Ok();
            }

            var toAddress = _configuration["Contact:ToAddress"] ?? "pavelangelov2003.rz@gmail.com";

            // Read screenshot bytes before entering the using block so the stream stays alive
            byte[]? screenshotBytes = null;
            string? screenshotContentType = null;
            string? screenshotExt = null;

            if (screenshot != null)
            {
                using var ms = new MemoryStream();
                await screenshot.CopyToAsync(ms);
                screenshotBytes = ms.ToArray();
                screenshotContentType = screenshot.ContentType;
                screenshotExt = screenshotContentType.Contains("png") ? ".png"
                              : screenshotContentType.Contains("webp") ? ".webp"
                              : ".jpg";
            }

            // --- Build and send the email ---
            try
            {
                using var mail = new MailMessage
                {
                    From = new MailAddress(smtpSettings.FromAddress, "Warrancy Website"),
                    Subject = $"[Website Contact] [{category}] from {name}",
                    IsBodyHtml = false,
                    Body =
                        $"Website Contact Form\n" +
                        $"{'='.ToString().PadRight(40, '=')}\n\n" +
                        $"Name     : {name}\n" +
                        $"Email    : {email}\n" +
                        $"Category : {category}\n\n" +
                        $"Message\n" +
                        $"-------\n" +
                        $"{message}\n"
                };

                mail.ReplyToList.Add(new MailAddress(email, name));
                mail.To.Add(toAddress);

                if (screenshotBytes != null)
                {
                    // Use a new MemoryStream from the copied bytes — Attachment takes ownership of the stream
                    var attachStream = new MemoryStream(screenshotBytes);
                    mail.Attachments.Add(new Attachment(attachStream, $"screenshot{screenshotExt}", screenshotContentType));
                }

                using var smtpClient = new SmtpClient(smtpSettings.Host, smtpSettings.Port)
                {
                    EnableSsl = smtpSettings.EnableSsl,
                    Credentials = new NetworkCredential(smtpSettings.Username, smtpSettings.Password)
                };

                await smtpClient.SendMailAsync(mail);
                _logger.LogInformation("[Contact] Message from {Name} <{Email}> forwarded to {To}", name, email, toAddress);
            }
            catch (Exception ex)
            {
                // Email is best-effort — don't expose internal errors to the client
                _logger.LogError(ex, "[Contact] Failed to send email from {Name} <{Email}>", name, email);
            }

            return Ok();
        }
    }
}
