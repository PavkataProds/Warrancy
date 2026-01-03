namespace WarrancyApplication.Models.Types
{
    /// <summary>
    /// A simple document type for storing file attachments without complex metadata.
    /// Used for the "Add File" option where users just want to upload and organize files.
    /// </summary>
    public class SimpleFileDocument : Document
    {
        public string? Description { get; set; }
        public string? Category { get; set; }
        public DateTime? FileDate { get; set; }
        public string? Tags { get; set; }
    }
}
