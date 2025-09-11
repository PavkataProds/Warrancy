namespace WarrancyBackend.Document.Type
{
    public class Receipt : Document
    {
        public decimal Amount { get; set; }
        public DateTime PurchaseDate { get; set; }
        public required string Vendor { get; set; }
    }
}
