namespace WarrancyBackend.Document.Type
{
    using System;

    public class Certificate : Document
    {
        public string? CertificateNumber { get; set; }
        public required DateTime IssueDate { get; set; }
        public required DateTime ExpirationDate { get; set; }
        public required string IssuingAuthority { get; set; }
        public required string CertificateType { get; set; }
        public string? HolderName { get; set; }
        public string? Status { get; set; } // Active, Expired, Revoked, etc.
        public string? Scope { get; set; } // What the certificate covers
        public string? StandardReference { get; set; } // ISO standards, etc.
        public string? Description { get; set; }
        public string? Notes { get; set; }
    }
}