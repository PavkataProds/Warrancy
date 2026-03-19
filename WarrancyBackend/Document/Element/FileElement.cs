namespace WarrancyBackend.Document.Element
{
    public class FileElement : DocumentElement
    {
        public required string FileName { get; set; }
        public required string FileUrl { get; set; }
        public string AttachmentCategory { get; set; } = "document"; // "product" or "document"
    }
}
