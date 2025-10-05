namespace WarrancyBackend.Document.Type
{
    using System;

    public class Invoice : Document
    {
        public required string InvoiceNumber { get; set; }
        public required DateTime IssueDate { get; set; }
        public required DateTime DueDate { get; set; }
        public required string SupplierName { get; set; }
        public required string CustomerName { get; set; }
        public required decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "USD";
        public decimal? TaxAmount { get; set; }
        public decimal? NetAmount { get; set; }
        public string? Status { get; set; } // Paid, Pending, Overdue, etc.
        public string? PaymentMethod { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string? Description { get; set; }
    }
}