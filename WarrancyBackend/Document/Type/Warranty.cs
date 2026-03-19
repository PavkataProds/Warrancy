namespace WarrancyBackend.Document.Type
{
    using System;

    public class Warranty : Document
    {
        public required DateTime WarrantyStart { get; set; }
        public required DateTime ExpirationDate { get; set; }
        public required string ProductName { get; set; }
        public string? SerialNumber { get; set; }
        public required string Category { get; set; }
        public string? StoreName { get; set; }
        public string? Notes { get; set; }
    }
}
