namespace WarrancyApplication.Models
{
    using System.Text.Json.Serialization;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum NotificationType
    {
        WarrantyExpiring = 0,
        CertificateExpiring = 1,
        ContractEnding = 2,
        InvoiceDue = 3,
        DocumentUploaded = 4,
        SubscriptionExpiring = 5,
        SystemAnnouncement = 6,
        WarrantyExpired = 7,
        CertificateExpired = 8,
        ContractExpired = 9
    }
}
