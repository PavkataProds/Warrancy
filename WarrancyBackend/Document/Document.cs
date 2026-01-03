namespace WarrancyBackend.Document
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using WarrancyBackend.Document.Element;
    using WarrancyBackend.Document.Type;

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(Warranty), "Warranty")]
    [JsonDerivedType(typeof(Contract), "Contract")]
    [JsonDerivedType(typeof(Invoice), "Invoice")]
    [JsonDerivedType(typeof(Certificate), "Certificate")]
    [JsonDerivedType(typeof(Receipt), "Receipt")]
    [JsonDerivedType(typeof(TemplatedDocument), "TemplatedDocument")]
    [JsonDerivedType(typeof(SimpleFileDocument), "SimpleFileDocument")]
    public abstract class Document
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OwnerId { get; set; } // User who owns this document
        public required string Title { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Generic collection of document elements (could be text, image, file, etc.)
        public List<DocumentElement> Elements { get; set; } = new List<DocumentElement>();

        public void AddElement(DocumentElement element)
        {
            Elements.Add(element);
            UpdatedAt = DateTime.UtcNow;
        }

        public void RemoveElement(DocumentElement element)
        {
            Elements.Remove(element);
            UpdatedAt = DateTime.UtcNow;
        }
    }

}
