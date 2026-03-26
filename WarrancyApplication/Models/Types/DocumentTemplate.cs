namespace WarrancyApplication.Models.Types
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Represents a reusable document template with custom fields.
    /// Users can create templates and then create document instances based on them.
    /// </summary>
    public class DocumentTemplate
    {
        /// <summary>
        /// Unique identifier for the template
        /// </summary>
        [JsonPropertyName("id")]
        public Guid Id { get; set; } = Guid.NewGuid();
        
        /// <summary>
        /// Name of the template (e.g., "Personal Warranty", "Service Contract")
        /// </summary>
        [JsonPropertyName("name")]
        [Required]
        public required string Name { get; set; }
        
        /// <summary>
        /// Optional description explaining the template's purpose
        /// </summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }
        
        /// <summary>
        /// User ID of the template owner
        /// </summary>
        [JsonPropertyName("ownerId")]
        public Guid OwnerId { get; set; }
        
        /// <summary>
        /// When the template was created
        /// </summary>
        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        /// <summary>
        /// When the template was last modified
        /// </summary>
        [JsonPropertyName("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        /// <summary>
        /// Collection of fields that make up this template
        /// </summary>
        [JsonPropertyName("fields")]
        public List<TemplateField> Fields { get; set; } = new List<TemplateField>();
        
        /// <summary>
        /// Whether this template is shared with the community (future feature)
        /// </summary>
        [JsonPropertyName("isShared")]
        public bool IsShared { get; set; } = false;

        /// <summary>
        /// Localized field count text (e.g. "1 поле" or "3 полета" in BG)
        /// </summary>
        [JsonIgnore]
        public string FieldCountText
        {
            get
            {
                var loc = WarrancyApplication.Services.LocalizationService.Instance;
                return Fields.Count == 1
                    ? loc["Builder_FieldCountSingle"]
                    : loc.Get("Builder_FieldCount", Fields.Count);
            }
        }
    }
}
