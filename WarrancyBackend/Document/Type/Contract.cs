namespace WarrancyBackend.Document.Type
{
    using System;

    public class Contract : Document
    {
        public string? ContractNumber { get; set; }
        public required DateTime StartDate { get; set; }
        public required DateTime EndDate { get; set; }
        public required string ContractType { get; set; }
        public string? PartyA { get; set; } // First contracting party
        public string? PartyB { get; set; } // Second contracting party
        public decimal? ContractValue { get; set; }
        public string? Currency { get; set; }
        public string? Status { get; set; } // Active, Expired, Terminated, etc.
        public string? Description { get; set; }
        public string? Notes { get; set; }
    }
}