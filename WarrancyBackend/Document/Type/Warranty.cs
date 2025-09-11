namespace WarrancyBackend.Document.Type
{
    using System;

    public class Warranty : Document
    {
        public DateTime ExpirationDate { get; set; }
        public required string ProductName { get; set; }
        public required string SerialNumber { get; set; }
    }

}
