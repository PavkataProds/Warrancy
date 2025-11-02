using DocumentModel = WarrancyBackend.Document.Document;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WarrancyBackend.Data;

namespace WarrancyBackend.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly WarrancyDbContext _context;

        public DocumentRepository(WarrancyDbContext context)
        {
            _context = context;
        }

        public async Task<DocumentModel?> GetByIdAsync(Guid id) =>
            await _context.Documents
                .Include(d => d.Elements)
                .FirstOrDefaultAsync(d => d.Id == id);

        public async Task<IEnumerable<DocumentModel>> GetByOwnerIdAsync(Guid ownerId) =>
            await _context.Documents
                .Include(d => d.Elements)
                .Where(d => d.OwnerId == ownerId)
                .ToListAsync();

        public async Task<IEnumerable<DocumentModel>> GetAllAsync() =>
            await _context.Documents
                .Include(d => d.Elements)
                .ToListAsync();

        public async Task AddAsync(DocumentModel document)
        {
            await _context.Documents.AddAsync(document);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(DocumentModel document)
        {
            // Detach any existing tracked entity with the same ID
            var existingEntry = _context.ChangeTracker.Entries<DocumentModel>()
                .FirstOrDefault(e => e.Entity.Id == document.Id);
            
            if (existingEntry != null)
            {
                existingEntry.State = EntityState.Detached;
            }

            // Now attach and mark as modified
            _context.Documents.Update(document);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var document = await _context.Documents.FindAsync(id);
            if (document != null)
            {
                _context.Documents.Remove(document);
                await _context.SaveChangesAsync();
            }
        }
    }
}
