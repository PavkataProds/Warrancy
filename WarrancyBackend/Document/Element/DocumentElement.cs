using System.Text.Json.Serialization;

namespace WarrancyBackend.Document.Element
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(TextElement), "text")]
    [JsonDerivedType(typeof(ImageElement), "image")]
    [JsonDerivedType(typeof(FileElement), "file")]
    public abstract class DocumentElement
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public int Order { get; set; } // Position in the document
    }
}
