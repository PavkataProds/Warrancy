namespace WarrancyBackend.Repositories
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.EntityFrameworkCore;
    using WarrancyBackend.Data;
    using WarrancyBackend.Document.Template;

    /// <summary>
    /// Repository implementation for DocumentTemplate CRUD operations
    /// </summary>
    public class TemplateRepository : ITemplateRepository
    {
        private readonly WarrancyDbContext _context;

        public TemplateRepository(WarrancyDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task<DocumentTemplate?> GetByIdAsync(Guid id)
        {
            return await _context.Templates
                .Include(t => t.Fields.OrderBy(f => f.Order))
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<DocumentTemplate>> GetByOwnerIdAsync(Guid ownerId)
        {
            return await _context.Templates
                .Include(t => t.Fields.OrderBy(f => f.Order))
                .Where(t => t.OwnerId == ownerId)
                .OrderByDescending(t => t.UpdatedAt)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<DocumentTemplate>> GetSharedTemplatesAsync()
        {
            return await _context.Templates
                .Include(t => t.Fields.OrderBy(f => f.Order))
                .Where(t => t.IsShared)
                .OrderByDescending(t => t.UpdatedAt)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<DocumentTemplate>> GetAllAsync()
        {
            return await _context.Templates
                .Include(t => t.Fields.OrderBy(f => f.Order))
                .OrderByDescending(t => t.UpdatedAt)
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<DocumentTemplate> AddAsync(DocumentTemplate template)
        {
            template.CreatedAt = DateTime.UtcNow;
            template.UpdatedAt = DateTime.UtcNow;
            
            _context.Templates.Add(template);
            await _context.SaveChangesAsync();
            
            return template;
        }

        /// <inheritdoc/>
        public async Task<DocumentTemplate> UpdateAsync(DocumentTemplate template)
        {
            template.UpdatedAt = DateTime.UtcNow;
            
            _context.Templates.Update(template);
            await _context.SaveChangesAsync();
            
            return template;
        }

        /// <inheritdoc/>
        public async Task<bool> DeleteAsync(Guid id)
        {
            var template = await _context.Templates.FindAsync(id);
            if (template == null)
            {
                return false;
            }
            
            _context.Templates.Remove(template);
            await _context.SaveChangesAsync();
            
            return true;
        }

        /// <inheritdoc/>
        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _context.Templates.AnyAsync(t => t.Id == id);
        }

        /// <inheritdoc/>
        public async Task<bool> IsOwnerAsync(Guid templateId, Guid userId)
        {
            return await _context.Templates
                .AnyAsync(t => t.Id == templateId && t.OwnerId == userId);
        }
    }
}
