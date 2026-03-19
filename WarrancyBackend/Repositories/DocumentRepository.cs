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
                .AsNoTracking()
                .Include(d => d.Elements)
                .Where(d => d.OwnerId == ownerId)
                .ToListAsync();

        public async Task<IEnumerable<T>> GetByOwnerIdAsync<T>(Guid ownerId) where T : DocumentModel =>
            await _context.Documents
                .AsNoTracking()
                .OfType<T>()
                .Include(d => d.Elements)
                .Where(d => d.OwnerId == ownerId)
                .ToListAsync();

        public async Task<IEnumerable<DocumentModel>> GetAllAsync() =>
            await _context.Documents
                .AsNoTracking()
                .Include(d => d.Elements)
                .ToListAsync();

        public async Task AddAsync(DocumentModel document)
        {
            await _context.Documents.AddAsync(document);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(DocumentModel document)
        {
            // STEP 1: Load the existing document with its elements
            var existingDocument = await _context.Documents
                .Include(d => d.Elements)
                .FirstOrDefaultAsync(d => d.Id == document.Id);
            
            if (existingDocument == null)
            {
                throw new KeyNotFoundException($"Document with ID {document.Id} not found");
            }

            // STEP 2: Remove and detach all old elements completely
            foreach (var oldElement in existingDocument.Elements.ToList())
            {
                _context.Entry(oldElement).State = EntityState.Detached;
            }
            _context.DocumentElements.RemoveRange(existingDocument.Elements);
            existingDocument.Elements.Clear();

            // STEP 3: Update all properties using SetValues (handles base Document properties)
            _context.Entry(existingDocument).CurrentValues.SetValues(document);
            
            // STEP 4: Handle polymorphic properties manually by type
            // SetValues doesn't copy derived class properties, so we need to do it explicitly
            if (document is WarrancyBackend.Document.Type.Warranty incomingWarranty && 
                existingDocument is WarrancyBackend.Document.Type.Warranty existingWarranty)
            {
                existingWarranty.ProductName = incomingWarranty.ProductName;
                existingWarranty.SerialNumber = incomingWarranty.SerialNumber;
                existingWarranty.Category = incomingWarranty.Category;
                existingWarranty.WarrantyStart = incomingWarranty.WarrantyStart;
                existingWarranty.ExpirationDate = incomingWarranty.ExpirationDate;
                existingWarranty.StoreName = incomingWarranty.StoreName;
                existingWarranty.Notes = incomingWarranty.Notes;
            }
            else if (document is WarrancyBackend.Document.Type.Contract incomingContract && 
                     existingDocument is WarrancyBackend.Document.Type.Contract existingContract)
            {
                existingContract.ContractNumber = incomingContract.ContractNumber;
                existingContract.ContractType = incomingContract.ContractType;
                existingContract.PartyA = incomingContract.PartyA;
                existingContract.PartyB = incomingContract.PartyB;
                existingContract.StartDate = incomingContract.StartDate;
                existingContract.EndDate = incomingContract.EndDate;
                existingContract.ContractValue = incomingContract.ContractValue;
                existingContract.Currency = incomingContract.Currency;
                existingContract.Status = incomingContract.Status;
                existingContract.Description = incomingContract.Description;
                existingContract.Notes = incomingContract.Notes;
            }
            else if (document is WarrancyBackend.Document.Type.Invoice incomingInvoice && 
                     existingDocument is WarrancyBackend.Document.Type.Invoice existingInvoice)
            {
                existingInvoice.InvoiceNumber = incomingInvoice.InvoiceNumber;
                existingInvoice.SupplierName = incomingInvoice.SupplierName;
                existingInvoice.CustomerName = incomingInvoice.CustomerName;
                existingInvoice.IssueDate = incomingInvoice.IssueDate;
                existingInvoice.DueDate = incomingInvoice.DueDate;
                existingInvoice.TotalAmount = incomingInvoice.TotalAmount;
                existingInvoice.TaxAmount = incomingInvoice.TaxAmount;
                existingInvoice.Currency = incomingInvoice.Currency;
                existingInvoice.Status = incomingInvoice.Status;
                existingInvoice.PaymentMethod = incomingInvoice.PaymentMethod;
                existingInvoice.PaymentDate = incomingInvoice.PaymentDate;
                existingInvoice.Description = incomingInvoice.Description;
                existingInvoice.Notes = incomingInvoice.Notes;
            }
            else if (document is WarrancyBackend.Document.Type.Certificate incomingCertificate && 
                     existingDocument is WarrancyBackend.Document.Type.Certificate existingCertificate)
            {
                existingCertificate.CertificateNumber = incomingCertificate.CertificateNumber;
                existingCertificate.CertificateType = incomingCertificate.CertificateType;
                existingCertificate.HolderName = incomingCertificate.HolderName;
                existingCertificate.IssuingAuthority = incomingCertificate.IssuingAuthority;
                existingCertificate.IssueDate = incomingCertificate.IssueDate;
                existingCertificate.ExpirationDate = incomingCertificate.ExpirationDate;
                existingCertificate.Status = incomingCertificate.Status;
                existingCertificate.Scope = incomingCertificate.Scope;
                existingCertificate.StandardReference = incomingCertificate.StandardReference;
                existingCertificate.Description = incomingCertificate.Description;
                existingCertificate.Notes = incomingCertificate.Notes;
            }
            else if (document is WarrancyBackend.Document.Type.SimpleFileDocument incomingSimpleFile && 
                     existingDocument is WarrancyBackend.Document.Type.SimpleFileDocument existingSimpleFile)
            {
                existingSimpleFile.Category = incomingSimpleFile.Category;
            }
            
            // STEP 5: Add new elements as completely fresh entities
            // Mark them as Added explicitly to avoid any tracking confusion
            foreach (var element in document.Elements)
            {
                element.Id = Guid.NewGuid(); // Fresh ID
                _context.Entry(element).State = EntityState.Added; // Explicitly mark as new
                existingDocument.Elements.Add(element);
            }

            // STEP 6: Update timestamp and save
            existingDocument.UpdatedAt = DateTime.UtcNow;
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
