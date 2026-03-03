namespace WarrancyApplication.Models.Types
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using WarrancyApplication.Converters;

    /// <summary>
    /// Represents a document created from a custom template with user-defined fields.
    /// </summary>
    public class TemplatedDocument : Document
    {
        /// <summary>
        /// Reference to the template used to create this document
        /// </summary>
        [JsonPropertyName("templateId")]
        public Guid? TemplateId { get; set; }
        
        /// <summary>
        /// Name of the template (kept for backward compatibility and display purposes)
        /// </summary>
        [JsonPropertyName("templateName")]
        public required string TemplateName { get; set; }
        
        /// <summary>
        /// Dictionary storing the field values.
        /// Key: FieldId (Guid as string), Value: Field value (object).
        /// The converter serializes this as a JSON string on the wire because the
        /// backend stores FieldValues as a plain string column.
        /// </summary>
        [JsonPropertyName("fieldValues")]
        [JsonConverter(typeof(FieldValuesJsonConverter))]
        public Dictionary<string, object>? FieldValues { get; set; }
    }
}