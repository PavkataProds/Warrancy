namespace WarrancyBackend.Services
{
    public class DocumentScanResult
    {
        public string FullText { get; set; } = string.Empty;
        public List<DocumentScanPage> Pages { get; set; } = new();
        public List<DocumentScanEntity> Entities { get; set; } = new();
    }

    public class DocumentScanPage
    {
        public int PageNumber { get; set; }
        public string Text { get; set; } = string.Empty;
    }

    public class DocumentScanEntity
    {
        public string Type { get; set; } = string.Empty;
        public string MentionText { get; set; } = string.Empty;
        public float Confidence { get; set; }
    }

    public interface IDocumentScanService
    {
        /// <summary>
        /// Processes a document image using Google Cloud Document AI OCR.
        /// </summary>
        /// <param name="fileStream">The document image stream</param>
        /// <param name="mimeType">MIME type of the file (e.g., image/jpeg, application/pdf)</param>
        /// <returns>Extracted text and entities from the document</returns>
        Task<DocumentScanResult> ScanDocumentAsync(Stream fileStream, string mimeType);
    }
}
