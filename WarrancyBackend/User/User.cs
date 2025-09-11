namespace WarrancyBackend.User
{
    using WarrancyBackend.Document;
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public required string Email { get; set; }
        public required string Name { get; set; }
        public required string PasswordHash { get; set; }
        public List<Document> Documents { get; set; } = new List<Document>();
    }
}
