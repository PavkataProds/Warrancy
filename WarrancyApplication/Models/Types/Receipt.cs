using System;

namespace WarrancyApplication.Models.Types
{
    public class Receipt : Document
    {
        public decimal Amount { get; set; }
        public DateTime PurchaseDate { get; set; }
        public required string Vendor { get; set; }
    }
}