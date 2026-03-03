namespace WarrancyBackend.Document.Template
{
    using System;
    using System.ComponentModel.DataAnnotations;

    /// <summary>
    /// Represents a single field definition in a document template.
    /// </summary>
    public class TemplateField
    {
        /// <summary>
        /// Unique identifier for the field
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();
        
        /// <summary>
        /// Internal field name (used for storage and reference)
        /// </summary>
        [Required]
        [MaxLength(100)]
        public required string FieldName { get; set; }
        
        /// <summary>
        /// User-facing label displayed in forms
        /// </summary>
        [Required]
        [MaxLength(200)]
        public required string FieldLabel { get; set; }
        
        /// <summary>
        /// Type of the field (text, number, date, etc.)
        /// </summary>
        [Required]
        public FieldType Type { get; set; }
        
        /// <summary>
        /// Whether this field must be filled out
        /// </summary>
        public bool IsRequired { get; set; }
        
        /// <summary>
        /// Display order of the field in the form
        /// </summary>
        public int Order { get; set; }
        
        /// <summary>
        /// Default value when creating a new document instance
        /// </summary>
        [MaxLength(500)]
        public string? DefaultValue { get; set; }
        
        /// <summary>
        /// JSON string containing validation rules (for complex validation scenarios)
        /// </summary>
        public string? ValidationRules { get; set; }
        
        /// <summary>
        /// Additional configuration options for the field
        /// </summary>
        public FieldOptions? Options { get; set; }
        
        /// <summary>
        /// Foreign key to the parent template
        /// </summary>
        [Required]
        public Guid TemplateId { get; set; }
    }
}
