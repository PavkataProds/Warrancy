namespace WarrancyBackend.Document.Template
{
    using System.Collections.Generic;

    /// <summary>
    /// Configuration options for template fields, including validation rules and dropdown values.
    /// </summary>
    public class FieldOptions
    {
        /// <summary>
        /// Available values for dropdown and multi-select fields
        /// </summary>
        public List<string>? DropdownValues { get; set; }
        
        /// <summary>
        /// Placeholder text displayed in the field when empty
        /// </summary>
        public string? Placeholder { get; set; }
        
        /// <summary>
        /// Minimum length for text inputs
        /// </summary>
        public int? MinLength { get; set; }
        
        /// <summary>
        /// Maximum length for text inputs
        /// </summary>
        public int? MaxLength { get; set; }
        
        /// <summary>
        /// Minimum numeric value
        /// </summary>
        public decimal? MinValue { get; set; }
        
        /// <summary>
        /// Maximum numeric value
        /// </summary>
        public decimal? MaxValue { get; set; }
        
        /// <summary>
        /// Allowed file extensions for Image and File field types (e.g., ".jpg", ".pdf").
        /// When null, default extensions for the field type are used.
        /// </summary>
        public List<string>? AllowedExtensions { get; set; }
        
        /// <summary>
        /// Maximum file size in bytes for Image and File field types.
        /// When null, the server default (10 MB) is used.
        /// </summary>
        public long? MaxFileSize { get; set; }
    }
}
