using System;

namespace WarrancyApplication.Models.Types
{
    public class Receipt : Document
    {
        public required decimal Amount { get; set; }
        public required DateTime PurchaseDate { get; set; }
        public required string Vendor { get; set; }
        public string? Category { get; set; }
        public string? PaymentMethod { get; set; }
        public string Currency { get; set; } = "USD";
        public string? Notes { get; set; }
    }
}