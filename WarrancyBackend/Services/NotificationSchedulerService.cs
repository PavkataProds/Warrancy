using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WarrancyBackend.Document.Element;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Notification;
using WarrancyBackend.Repositories;

namespace WarrancyBackend.Services
{
    public class NotificationSchedulerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationSchedulerService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromHours(12);

        public NotificationSchedulerService(IServiceScopeFactory scopeFactory, ILogger<NotificationSchedulerService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[NotificationScheduler] Starting notification scheduler...");

            // Wait before the first run so the heavy DB scan doesn't compete with
            // user requests during the cold-start window.
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation("[NotificationScheduler] Running scheduled notification check...");
                    await CheckAndCreateNotificationsAsync(stoppingToken);
                    _logger.LogInformation("[NotificationScheduler] Scheduled notification check completed.");
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[NotificationScheduler] Error during scheduled check");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("[NotificationScheduler] Notification scheduler stopped.");
        }

        private async Task CheckAndCreateNotificationsAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var documentRepo = scope.ServiceProvider.GetRequiredService<IDocumentRepository>();
            var notificationRepo = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
            var userRepo = scope.ServiceProvider.GetRequiredService<IUserRepository>();

            var pushService = scope.ServiceProvider.GetRequiredService<IPushNotificationService>();

            var users = await userRepo.GetAllAsync();
            var userList = users.ToList();
            _logger.LogInformation("[NotificationScheduler] Checking notifications for {UserCount} users", userList.Count);

            foreach (var user in userList)
            {
                if (stoppingToken.IsCancellationRequested) break;

                try
                {
                    // Get user's notification preferences
                    var preferences = (await notificationRepo.GetPreferencesAsync(user.Id)).ToList();
                    var documents = (await documentRepo.GetByOwnerIdAsync(user.Id)).ToList();

                    var newNotifications = new List<Notification.Notification>();

                    // Check warranties
                    var warrantyPref = preferences.FirstOrDefault(p => p.NotificationType == NotificationType.WarrantyExpiring);
                    if (warrantyPref == null || warrantyPref.IsEnabled)
                    {
                        var reminderDays = ParseReminderDays(warrantyPref?.ReminderDays ?? "30,14,1");
                        var warranties = documents.OfType<Warranty>().ToList();

                        foreach (var warranty in warranties)
                        {
                            var imageUrl = warranty.Elements.OfType<ImageElement>().FirstOrDefault()?.ImageUrl;
                            var notifications = await CreateExpirationNotifications(
                                notificationRepo, user.Id, warranty.Id, warranty.ProductName,
                                warranty.ExpirationDate, reminderDays,
                                NotificationType.WarrantyExpiring, NotificationType.WarrantyExpired,
                                "warranty", imageUrl);
                            newNotifications.AddRange(notifications);
                            await notificationRepo.BackfillDocumentImageUrlAsync(warranty.Id, imageUrl);
                        }
                    }

                    // Check certificates
                    var certPref = preferences.FirstOrDefault(p => p.NotificationType == NotificationType.CertificateExpiring);
                    if (certPref == null || certPref.IsEnabled)
                    {
                        var reminderDays = ParseReminderDays(certPref?.ReminderDays ?? "30,14,1");
                        var certificates = documents.OfType<Certificate>().ToList();

                        foreach (var cert in certificates)
                        {
                            var imageUrl = cert.Elements.OfType<ImageElement>().FirstOrDefault()?.ImageUrl;
                            var notifications = await CreateExpirationNotifications(
                                notificationRepo, user.Id, cert.Id, cert.Title,
                                cert.ExpirationDate, reminderDays,
                                NotificationType.CertificateExpiring, NotificationType.CertificateExpired,
                                "certificate", imageUrl);
                            newNotifications.AddRange(notifications);
                            await notificationRepo.BackfillDocumentImageUrlAsync(cert.Id, imageUrl);
                        }
                    }

                    // Check contracts
                    var contractPref = preferences.FirstOrDefault(p => p.NotificationType == NotificationType.ContractEnding);
                    if (contractPref == null || contractPref.IsEnabled)
                    {
                        var reminderDays = ParseReminderDays(contractPref?.ReminderDays ?? "30,14,1");
                        var contracts = documents.OfType<Contract>().ToList();

                        foreach (var contract in contracts)
                        {
                            var imageUrl = contract.Elements.OfType<ImageElement>().FirstOrDefault()?.ImageUrl;
                            var notifications = await CreateExpirationNotifications(
                                notificationRepo, user.Id, contract.Id, contract.Title,
                                contract.EndDate, reminderDays,
                                NotificationType.ContractEnding, NotificationType.ContractExpired,
                                "contract", imageUrl);
                            newNotifications.AddRange(notifications);
                            await notificationRepo.BackfillDocumentImageUrlAsync(contract.Id, imageUrl);
                        }
                    }

                    // Check invoices
                    var invoicePref = preferences.FirstOrDefault(p => p.NotificationType == NotificationType.InvoiceDue);
                    if (invoicePref != null && invoicePref.IsEnabled)
                    {
                        var reminderDays = ParseReminderDays(invoicePref.ReminderDays ?? "7,1");
                        var invoices = documents.OfType<Invoice>().ToList();

                        foreach (var invoice in invoices)
                        {
                            var imageUrl = invoice.Elements.OfType<ImageElement>().FirstOrDefault()?.ImageUrl;
                            await notificationRepo.BackfillDocumentImageUrlAsync(invoice.Id, imageUrl);
                            foreach (var days in reminderDays)
                            {
                                var daysUntilDue = (invoice.DueDate - DateTime.UtcNow).TotalDays;
                                if (daysUntilDue > days - 0.5 && daysUntilDue <= days + 0.5)
                                {
                                    var exists = await notificationRepo.ExistsAsync(
                                        user.Id, invoice.Id, NotificationType.InvoiceDue, days);
                                    if (!exists)
                                    {
                                        newNotifications.Add(new Notification.Notification
                                        {
                                            UserId = user.Id,
                                            Type = NotificationType.InvoiceDue,
                                            Priority = days <= 1 ? NotificationPriority.Urgent : NotificationPriority.High,
                                            Title = $"Invoice Due in {days} Day{(days == 1 ? "" : "s")}",
                                            Message = $"Invoice \"{invoice.Title}\" ({invoice.InvoiceNumber}) is due in {days} day{(days == 1 ? "" : "s")}. Amount: {invoice.TotalAmount:C} {invoice.Currency}.",
                                            RelatedDocumentId = invoice.Id,
                                            DocumentImageUrl = imageUrl,
                                            ExpiresAt = DateTime.UtcNow.AddDays(30)
                                        });
                                    }
                                }
                            }
                        }
                    }

                    // Check subscription expiration
                    var subPref = preferences.FirstOrDefault(p => p.NotificationType == NotificationType.SubscriptionExpiring);
                    if ((subPref == null || subPref.IsEnabled) && user.SubscriptionExpiresAt.HasValue && user.IsSubscriptionActive)
                    {
                        var subReminderDays = ParseReminderDays(subPref?.ReminderDays ?? "14,7,1");
                        foreach (var days in subReminderDays)
                        {
                            var daysUntilExpiry = (user.SubscriptionExpiresAt.Value - DateTime.UtcNow).TotalDays;
                            if (daysUntilExpiry > days - 0.5 && daysUntilExpiry <= days + 0.5)
                            {
                                var exists = await notificationRepo.ExistsAsync(
                                    user.Id, null, NotificationType.SubscriptionExpiring, days);
                                if (!exists)
                                {
                                    newNotifications.Add(new Notification.Notification
                                    {
                                        UserId = user.Id,
                                        Type = NotificationType.SubscriptionExpiring,
                                        Priority = days <= 1 ? NotificationPriority.Urgent : NotificationPriority.High,
                                        Title = $"Subscription Expiring in {days} Day{(days == 1 ? "" : "s")}",
                                        Message = $"Your {user.SubscriptionTier} subscription expires in {days} day{(days == 1 ? "" : "s")}. Renew to keep your premium features.",
                                        RelatedDocumentId = null,
                                        ExpiresAt = DateTime.UtcNow.AddDays(30)
                                    });
                                }
                            }
                        }
                    }

                    if (newNotifications.Count > 0)
                    {
                        await notificationRepo.AddRangeAsync(newNotifications);
                        _logger.LogInformation("[NotificationScheduler] Created {Count} notifications for user {UserId}", newNotifications.Count, user.Id);

                        // Get the current unread count (including the newly added notifications)
                        // so the badge on each push reflects the true total.
                        var unreadCount = await notificationRepo.GetUnreadCountAsync(user.Id);

                        // Send push notifications for each new notification where user has PushEnabled
                        foreach (var notification in newNotifications)
                        {
                            try
                            {
                                var pref = preferences.FirstOrDefault(p => p.NotificationType == notification.Type);
                                if (pref == null || pref.PushEnabled)
                                {
                                    await pushService.SendPushAsync(
                                        notification.UserId,
                                        notification.Title,
                                        notification.Message,
                                        new Dictionary<string, string>
                                        {
                                            { "notificationId", notification.Id.ToString() },
                                            { "type", notification.Type.ToString() },
                                            { "badge", unreadCount.ToString() }
                                        });
                                    _logger.LogInformation("[NotificationScheduler] Push sent for notification {NotificationId} to user {UserId}",
                                        notification.Id, user.Id);
                                }
                            }
                            catch (Exception pushEx)
                            {
                                _logger.LogError(pushEx, "[NotificationScheduler] Failed to send push for notification {NotificationId}", notification.Id);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[NotificationScheduler] Error processing user {UserId}", user.Id);
                }
            }
        }

        private static async Task<List<Notification.Notification>> CreateExpirationNotifications(
            INotificationRepository notificationRepo,
            Guid userId, Guid documentId, string itemName, DateTime expirationDate,
            List<int> reminderDays, NotificationType expiringType, NotificationType expiredType,
            string itemType, string? imageUrl = null)
        {
            var notifications = new List<Notification.Notification>();
            var daysUntilExpiry = (expirationDate - DateTime.UtcNow).TotalDays;

            // Check if already expired
            if (daysUntilExpiry < -0.5 && daysUntilExpiry > -1.5)
            {
                var exists = await notificationRepo.ExistsAsync(userId, documentId, expiredType, 0);
                if (!exists)
                {
                    notifications.Add(new Notification.Notification
                    {
                        UserId = userId,
                        Type = expiredType,
                        Priority = NotificationPriority.Urgent,
                        Title = $"{char.ToUpper(itemType[0])}{itemType.Substring(1)} Expired",
                        Message = $"Your {itemType} for \"{itemName}\" has expired.",
                        RelatedDocumentId = documentId,
                        DocumentImageUrl = imageUrl,
                        ExpiresAt = DateTime.UtcNow.AddDays(30)
                    });
                }
            }

            // Check each reminder window
            foreach (var days in reminderDays)
            {
                if (daysUntilExpiry > days - 0.5 && daysUntilExpiry <= days + 0.5)
                {
                    var exists = await notificationRepo.ExistsAsync(userId, documentId, expiringType, days);
                    if (!exists)
                    {
                        notifications.Add(new Notification.Notification
                        {
                            UserId = userId,
                            Type = expiringType,
                            Priority = days <= 1 ? NotificationPriority.Urgent : days <= 7 ? NotificationPriority.High : NotificationPriority.Normal,
                            Title = $"{char.ToUpper(itemType[0])}{itemType.Substring(1)} Expiring in {days} Day{(days == 1 ? "" : "s")}",
                            Message = $"Your {itemType} for \"{itemName}\" expires in {days} day{(days == 1 ? "" : "s")}.",
                            RelatedDocumentId = documentId,
                            DocumentImageUrl = imageUrl,
                            ExpiresAt = DateTime.UtcNow.AddDays(30)
                        });
                    }
                }
            }

            return notifications;
        }

        private static List<int> ParseReminderDays(string reminderDaysString)
        {
            if (string.IsNullOrWhiteSpace(reminderDaysString))
                return new List<int> { 30, 14, 1 };

            return reminderDaysString
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var d) ? d : -1)
                .Where(d => d > 0)
                .OrderByDescending(d => d)
                .ToList();
        }
    }
}
