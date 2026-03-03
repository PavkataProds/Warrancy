namespace WarrancyBackend.Repositories
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using WarrancyBackend.Document.Template;

    /// <summary>
    /// Repository interface for DocumentTemplate CRUD operations
    /// </summary>
    public interface ITemplateRepository
    {
        /// <summary>
        /// Get a template by its unique identifier
        /// </summary>
        Task<DocumentTemplate?> GetByIdAsync(Guid id);
        
        /// <summary>
        /// Get all templates owned by a specific user
        /// </summary>
        Task<IEnumerable<DocumentTemplate>> GetByOwnerIdAsync(Guid ownerId);
        
        /// <summary>
        /// Get all shared/public templates (future feature)
        /// </summary>
        Task<IEnumerable<DocumentTemplate>> GetSharedTemplatesAsync();
        
        /// <summary>
        /// Get all templates (admin function)
        /// </summary>
        Task<IEnumerable<DocumentTemplate>> GetAllAsync();
        
        /// <summary>
        /// Add a new template to the database
        /// </summary>
        Task<DocumentTemplate> AddAsync(DocumentTemplate template);
        
        /// <summary>
        /// Update an existing template
        /// </summary>
        Task<DocumentTemplate> UpdateAsync(DocumentTemplate template);
        
        /// <summary>
        /// Delete a template by ID
        /// </summary>
        Task<bool> DeleteAsync(Guid id);
        
        /// <summary>
        /// Check if a template exists
        /// </summary>
        Task<bool> ExistsAsync(Guid id);
        
        /// <summary>
        /// Check if a user owns a specific template
        /// </summary>
        Task<bool> IsOwnerAsync(Guid templateId, Guid userId);
    }
}
