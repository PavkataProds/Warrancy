namespace WarrancyBackend.Notification
{
    using System;

    public class NotificationPreference
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public NotificationType NotificationType { get; set; }
        public bool IsEnabled { get; set; } = true;
        public string ReminderDays { get; set; } = "30,14,1";
        public bool PushEnabled { get; set; } = true;
    }
}
