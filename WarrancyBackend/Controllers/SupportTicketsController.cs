using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WarrancyBackend.Data;
using WarrancyBackend.Middleware;
using WarrancyBackend.Services;
using WarrancyBackend.SupportTicket;

namespace WarrancyBackend.Controllers
{
    public class CooldownResponse
    {
        public bool CanSubmit { get; set; }
        public int RemainingSeconds { get; set; }
    }

    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class SupportTicketsController : ControllerBase
    {
        private readonly WarrancyDbContext _db;
        private readonly ISupportEmailService _emailService;
        private readonly IBlobStorageService _blobStorageService;
        private readonly IConfiguration _configuration;
        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);
        private static readonly string[] AllowedImageTypes = { "image/jpeg", "image/jpg", "image/png", "image/webp" };
        private const long MaxScreenshotSize = 5 * 1024 * 1024; // 5 MB

        public SupportTicketsController(
            WarrancyDbContext db,
            ISupportEmailService emailService,
            IBlobStorageService blobStorageService,
            IConfiguration configuration)
        {
            _db = db;
            _emailService = emailService;
            _blobStorageService = blobStorageService;
            _configuration = configuration;
        }

        /// <summary>
        /// Submit a new support ticket with an optional screenshot.
        /// Accepts multipart/form-data: message (required), appVersion, platform, screenshot (file).
        /// Enforces a 15-minute cooldown per user.
        /// </summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Submit(
            [FromForm] string message,
            [FromForm] string? appVersion,
            [FromForm] string? platform,
            IFormFile? screenshot)
        {
            var userGuid = HttpContext.GetResolvedUserId();
            if (userGuid == null)
                return Unauthorized("User ID not found in token");

            Debug.WriteLine($"[Backend] POST /api/supporttickets from user {userGuid}");

            // Validate message
            if (string.IsNullOrWhiteSpace(message) || message.Length > 500)
                return BadRequest("Message is required and must be 500 characters or less.");

            // Validate screenshot if provided
            if (screenshot != null)
            {
                if (screenshot.Length > MaxScreenshotSize)
                    return BadRequest($"Screenshot exceeds {MaxScreenshotSize / 1024 / 1024}MB limit.");
                if (!AllowedImageTypes.Contains(screenshot.ContentType.ToLower()))
                    return BadRequest("Invalid image type. Only JPEG, PNG, and WebP are allowed.");
            }

            // Look up user for name/email
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userGuid.Value);
            if (user == null)
                return NotFound("User not found");

            // Anti-spam: check cooldown
            var lastTicket = await _db.SupportTickets
                .Where(t => t.UserId == userGuid.Value)
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            if (lastTicket != null)
            {
                var elapsed = DateTime.UtcNow - lastTicket.CreatedAt;
                if (elapsed < Cooldown)
                {
                    var remaining = Cooldown - elapsed;
                    Debug.WriteLine($"[Backend] Support ticket rate-limited for user {userGuid}. Remaining: {remaining.TotalSeconds:F0}s");
                    return StatusCode(429, new CooldownResponse
                    {
                        CanSubmit = false,
                        RemainingSeconds = (int)Math.Ceiling(remaining.TotalSeconds)
                    });
                }
            }

            // Upload screenshot to blob storage if provided
            string? screenshotUrl = null;
            if (screenshot != null)
            {
                try
                {
                    var ext = Path.GetExtension(screenshot.FileName)?.ToLower() ?? ".png";
                    var blobName = $"support-tickets/{userGuid}/{Guid.NewGuid()}{ext}";
                    using var stream = screenshot.OpenReadStream();
                    screenshotUrl = await _blobStorageService.UploadImageAsync(blobName, screenshot.ContentType, stream);
                    Debug.WriteLine($"[Backend] Screenshot uploaded: {screenshotUrl}");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[Backend] Screenshot upload failed (non-fatal): {ex.Message}");
                    // Continue without screenshot — don't fail the whole ticket
                }
            }

            var ticket = new SupportTicket.SupportTicket
            {
                UserId = userGuid.Value,
                UserName = user.Name,
                UserEmail = user.Email,
                Message = message.Trim(),
                AppVersion = appVersion,
                Platform = platform,
                ScreenshotUrl = screenshotUrl,
                CreatedAt = DateTime.UtcNow
            };

            _db.SupportTickets.Add(ticket);
            await _db.SaveChangesAsync();

            Debug.WriteLine($"[Backend] Support ticket {ticket.Id} created for user {userGuid}");

            // Fire-and-forget email — never delay the user's response for this
            _ = _emailService.SendTicketNotificationAsync(ticket);

            return Ok(new { ticketId = ticket.Id });
        }

        /// <summary>
        /// Check whether the current user can submit a ticket (cooldown status).
        /// </summary>
        [HttpGet("cooldown")]
        public async Task<IActionResult> GetCooldown()
        {
            var userGuid = HttpContext.GetResolvedUserId();
            if (userGuid == null)
                return Unauthorized("User ID not found in token");

            var lastTicket = await _db.SupportTickets
                .Where(t => t.UserId == userGuid.Value)
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefaultAsync();

            if (lastTicket == null)
                return Ok(new CooldownResponse { CanSubmit = true, RemainingSeconds = 0 });

            var elapsed = DateTime.UtcNow - lastTicket.CreatedAt;
            if (elapsed >= Cooldown)
                return Ok(new CooldownResponse { CanSubmit = true, RemainingSeconds = 0 });

            var remaining = Cooldown - elapsed;
            return Ok(new CooldownResponse
            {
                CanSubmit = false,
                RemainingSeconds = (int)Math.Ceiling(remaining.TotalSeconds)
            });
        }

        /// <summary>
        /// List all support tickets (admin use only — requires X-Admin-Key header).
        /// GET /api/supporttickets?skip=0&take=50
        /// </summary>
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ListTickets([FromQuery] int skip = 0, [FromQuery] int take = 50)
        {
            var expectedKey = _configuration["AdminApiKey"];
            if (string.IsNullOrWhiteSpace(expectedKey))
                return StatusCode(503, "Admin access is not configured.");

            if (!Request.Headers.TryGetValue("X-Admin-Key", out var providedKey) || providedKey != expectedKey)
                return Unauthorized("Invalid or missing X-Admin-Key header.");

            take = Math.Clamp(take, 1, 200);

            var tickets = await _db.SupportTickets
                .AsNoTracking()
                .OrderByDescending(t => t.CreatedAt)
                .Skip(skip)
                .Take(take)
                .Select(t => new
                {
                    t.Id,
                    t.UserName,
                    t.UserEmail,
                    t.Message,
                    t.ScreenshotUrl,
                    t.AppVersion,
                    t.Platform,
                    t.CreatedAt
                })
                .ToListAsync();

            var total = await _db.SupportTickets.CountAsync();

            Debug.WriteLine($"[Backend] Admin fetched {tickets.Count} support tickets (skip={skip}, take={take})");

            return Ok(new { total, skip, take, tickets });
        }
    }
}
