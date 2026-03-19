namespace WarrancyBackend.Services
{
    public class DocumentClassificationResult
    {
        public string DocumentType { get; set; } = "Unknown";
        public double Confidence { get; set; }
        public Dictionary<string, string> Fields { get; set; } = new();
    }

    public interface IDocumentClassificationService
    {
        /// <summary>
        /// Classifies a document from its OCR text and extracts structured fields using an LLM.
        /// </summary>
        Task<DocumentClassificationResult> ClassifyAndExtractAsync(string ocrText);
    }
}
