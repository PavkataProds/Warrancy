namespace WarrancyBackend.Document.Element
{
    public abstract class DocumentElement
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public int Order { get; set; } // Position in the document
    }
}
