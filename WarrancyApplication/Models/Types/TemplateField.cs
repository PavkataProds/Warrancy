namespace WarrancyApplication.Models.Types
{
    using System;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Represents a single field definition in a document template.
    /// </summary>
    public class TemplateField
    {
        /// <summary>
        /// Unique identifier for the field
        /// </summary>
        [JsonPropertyName("id")]
        public Guid Id { get; set; } = Guid.NewGuid();
        
        /// <summary>
        /// Internal field name (used for storage and reference)
        /// </summary>
        [JsonPropertyName("fieldName")]
        [Required]
        public required string FieldName { get; set; }
        
        /// <summary>
        /// User-facing label displayed in forms
        /// </summary>
        [JsonPropertyName("fieldLabel")]
        [Required]
        public required string FieldLabel { get; set; }
        
        /// <summary>
        /// Type of the field (text, number, date, etc.)
        /// </summary>
        [JsonPropertyName("type")]
        [Required]
        public FieldType Type { get; set; }
        
        /// <summary>
        /// Whether this field must be filled out
        /// </summary>
        [JsonPropertyName("isRequired")]
        public bool IsRequired { get; set; }
        
        /// <summary>
        /// Display order of the field in the form
        /// </summary>
        [JsonPropertyName("order")]
        public int Order { get; set; }
        
        /// <summary>
        /// Default value when creating a new document instance
        /// </summary>
        [JsonPropertyName("defaultValue")]
        public string? DefaultValue { get; set; }
        
        /// <summary>
        /// JSON string containing validation rules (for complex validation scenarios)
        /// </summary>
        [JsonPropertyName("validationRules")]
        public string? ValidationRules { get; set; }
        
        /// <summary>
        /// Additional configuration options for the field
        /// </summary>
        [JsonPropertyName("options")]
        public FieldOptions? Options { get; set; }
        
        /// <summary>
        /// Foreign key to the parent template
        /// </summary>
        [JsonPropertyName("templateId")]
        public Guid TemplateId { get; set; }
    }
}
