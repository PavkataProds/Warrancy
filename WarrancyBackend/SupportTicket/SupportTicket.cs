namespace WarrancyBackend.SupportTicket
{
    public class SupportTicket
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public required string UserName { get; set; }
        public required string UserEmail { get; set; }
        public required string Message { get; set; }
        public string? AppVersion { get; set; }
        public string? Platform { get; set; }
        public string? ScreenshotUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
