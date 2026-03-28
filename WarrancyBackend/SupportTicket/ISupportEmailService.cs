namespace WarrancyBackend.SupportTicket
{
    public interface ISupportEmailService
    {
        Task SendTicketNotificationAsync(SupportTicket ticket);
    }
}
