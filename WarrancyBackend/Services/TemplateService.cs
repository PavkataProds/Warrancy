namespace WarrancyBackend.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using WarrancyBackend.Document.Template;
    using WarrancyBackend.Repositories;

    /// <summary>
    /// Service for template business logic and validation
    /// </summary>
    public class TemplateService
    {
        private readonly ITemplateRepository _templateRepository;
        private const int MaxFieldsPerTemplate = 50; // Reasonable limit
        private const int MaxTemplateNameLength = 200;

        public TemplateService(ITemplateRepository templateRepository)
        {
            _templateRepository = templateRepository;
        }

        /// <summary>
        /// Get a template by ID with authorization check
        /// </summary>
        public async Task<DocumentTemplate?> GetTemplateAsync(Guid templateId, Guid userId)
        {
            var template = await _templateRepository.GetByIdAsync(templateId);
            
            // User can access their own templates or shared templates
            if (template != null && (template.OwnerId == userId || template.IsShared))
            {
                return template;
            }
            
            return null;
        }

        /// <summary>
        /// Get all templates for a user
        /// </summary>
        public async Task<IEnumerable<DocumentTemplate>> GetUserTemplatesAsync(Guid userId)
        {
            return await _templateRepository.GetByOwnerIdAsync(userId);
        }

        /// <summary>
        /// Get all shared/public templates
        /// </summary>
        public async Task<IEnumerable<DocumentTemplate>> GetSharedTemplatesAsync()
        {
            return await _templateRepository.GetSharedTemplatesAsync();
        }

        /// <summary>
        /// Create a new template with validation
        /// </summary>
        public async Task<(bool Success, string? Error, DocumentTemplate? Template)> CreateTemplateAsync(
            DocumentTemplate template, Guid userId)
        {
            // Validate template
            var validationError = ValidateTemplate(template);
            if (validationError != null)
            {
                return (false, validationError, null);
            }

            // Set owner
            template.OwnerId = userId;
            template.Id = Guid.NewGuid();
            
            // Set field IDs and ensure proper ordering
            for (int i = 0; i < template.Fields.Count; i++)
            {
                template.Fields[i].Id = Guid.NewGuid();
                template.Fields[i].TemplateId = template.Id;
                template.Fields[i].Order = i;
            }

            var createdTemplate = await _templateRepository.AddAsync(template);
            return (true, null, createdTemplate);
        }

        /// <summary>
        /// Update an existing template with authorization check
        /// </summary>
        public async Task<(bool Success, string? Error)> UpdateTemplateAsync(
            DocumentTemplate template, Guid userId)
        {
            // Check ownership
            var isOwner = await _templateRepository.IsOwnerAsync(template.Id, userId);
            if (!isOwner)
            {
                return (false, "Unauthorized: You do not own this template");
            }

            // Validate template
            var validationError = ValidateTemplate(template);
            if (validationError != null)
            {
                return (false, validationError);
            }

            // Ensure field ordering and template ID
            for (int i = 0; i < template.Fields.Count; i++)
            {
                template.Fields[i].TemplateId = template.Id;
                template.Fields[i].Order = i;
                
                // Ensure fields have IDs
                if (template.Fields[i].Id == Guid.Empty)
                {
                    template.Fields[i].Id = Guid.NewGuid();
                }
            }

            await _templateRepository.UpdateAsync(template);
            return (true, null);
        }

        /// <summary>
        /// Delete a template with authorization check
        /// </summary>
        public async Task<(bool Success, string? Error)> DeleteTemplateAsync(Guid templateId, Guid userId)
        {
            // Check ownership
            var isOwner = await _templateRepository.IsOwnerAsync(templateId, userId);
            if (!isOwner)
            {
                return (false, "Unauthorized: You do not own this template");
            }

            var deleted = await _templateRepository.DeleteAsync(templateId);
            if (!deleted)
            {
                return (false, "Template not found");
            }

            return (true, null);
        }

        /// <summary>
        /// Duplicate a template for the user
        /// </summary>
        public async Task<(bool Success, string? Error, DocumentTemplate? Template)> DuplicateTemplateAsync(
            Guid templateId, Guid userId)
        {
            var template = await GetTemplateAsync(templateId, userId);
            if (template == null)
            {
                return (false, "Template not found or access denied", null);
            }

            // Create a copy
            var duplicatedTemplate = new DocumentTemplate
            {
                Id = Guid.NewGuid(),
                Name = $"{template.Name} (Copy)",
                Description = template.Description,
                OwnerId = userId,
                IsShared = false, // Copies are not shared by default
                Fields = template.Fields.Select(f => new TemplateField
                {
                    Id = Guid.NewGuid(),
                    TemplateId = Guid.Empty, // Will be set when saving
                    FieldName = f.FieldName,
                    FieldLabel = f.FieldLabel,
                    Type = f.Type,
                    IsRequired = f.IsRequired,
                    Order = f.Order,
                    DefaultValue = f.DefaultValue,
                    ValidationRules = f.ValidationRules,
                    Options = f.Options != null ? new FieldOptions
                    {
                        DropdownValues = f.Options.DropdownValues?.ToList(),
                        Placeholder = f.Options.Placeholder,
                        MinLength = f.Options.MinLength,
                        MaxLength = f.Options.MaxLength,
                        MinValue = f.Options.MinValue,
                        MaxValue = f.Options.MaxValue
                    } : null
                }).ToList()
            };

            return await CreateTemplateAsync(duplicatedTemplate, userId);
        }

        /// <summary>
        /// Validate a template before saving
        /// </summary>
        private string? ValidateTemplate(DocumentTemplate template)
        {
            // Check template name
            if (string.IsNullOrWhiteSpace(template.Name))
            {
                return "Template name is required";
            }

            if (template.Name.Length > MaxTemplateNameLength)
            {
                return $"Template name cannot exceed {MaxTemplateNameLength} characters";
            }

            // Check field count
            if (template.Fields.Count == 0)
            {
                return "Template must have at least one field";
            }

            if (template.Fields.Count > MaxFieldsPerTemplate)
            {
                return $"Template cannot have more than {MaxFieldsPerTemplate} fields";
            }

            // Validate each field
            var fieldNames = new HashSet<string>();
            for (int i = 0; i < template.Fields.Count; i++)
            {
                var field = template.Fields[i];
                
                // Check field name
                if (string.IsNullOrWhiteSpace(field.FieldName))
                {
                    return $"Field at position {i + 1} has no name";
                }

                // Check for duplicate field names
                if (!fieldNames.Add(field.FieldName.ToLower()))
                {
                    return $"Duplicate field name: {field.FieldName}";
                }

                // Check field label
                if (string.IsNullOrWhiteSpace(field.FieldLabel))
                {
                    return $"Field '{field.FieldName}' has no label";
                }

                // Validate dropdown fields have options
                if (field.Type == FieldType.Dropdown || field.Type == FieldType.MultiSelect)
                {
                    if (field.Options?.DropdownValues == null || field.Options.DropdownValues.Count == 0)
                    {
                        return $"Dropdown field '{field.FieldName}' must have at least one option";
                    }
                }
            }

            return null; // Validation passed
        }
    }
}
