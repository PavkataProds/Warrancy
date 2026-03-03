namespace WarrancyBackend.Document.Template
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;

    /// <summary>
    /// Represents a reusable document template with custom fields.
    /// Users can create templates and then create document instances based on them.
    /// </summary>
    public class DocumentTemplate
    {
        /// <summary>
        /// Unique identifier for the template
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();
        
        /// <summary>
        /// Name of the template (e.g., "Personal Warranty", "Service Contract")
        /// </summary>
        [Required]
        [MaxLength(200)]
        public required string Name { get; set; }
        
        /// <summary>
        /// Optional description explaining the template's purpose
        /// </summary>
        [MaxLength(500)]
        public string? Description { get; set; }
        
        /// <summary>
        /// User ID of the template owner
        /// </summary>
        [Required]
        public Guid OwnerId { get; set; }
        
        /// <summary>
        /// When the template was created
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        /// <summary>
        /// When the template was last modified
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        /// <summary>
        /// Collection of fields that make up this template
        /// </summary>
        public List<TemplateField> Fields { get; set; } = new List<TemplateField>();
        
        /// <summary>
        /// Whether this template is shared with the community (future feature)
        /// </summary>
        public bool IsShared { get; set; } = false;
    }
}
