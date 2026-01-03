using Microsoft.EntityFrameworkCore;
using WarrancyBackend.User;
using WarrancyBackend.Document;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Document.Element;

namespace WarrancyBackend.Data
{
    /// <summary>
    /// Entity Framework Core DbContext for Warrancy application
    /// Manages database access for Users and Documents (Warranties, Contracts, Invoices, Certificates)
    /// </summary>
    public class WarrancyDbContext : DbContext
    {
        public WarrancyDbContext(DbContextOptions<WarrancyDbContext> options) : base(options)
        {
        }

        // Users table
        public DbSet<User.User> Users { get; set; } = null!;

        // Documents tables - polymorphic hierarchy
        public DbSet<Document.Document> Documents { get; set; } = null!;
        public DbSet<Warranty> Warranties { get; set; } = null!;
        public DbSet<Contract> Contracts { get; set; } = null!;
        public DbSet<Invoice> Invoices { get; set; } = null!;
        public DbSet<Certificate> Certificates { get; set; } = null!;
        public DbSet<SimpleFileDocument> SimpleFileDocuments { get; set; } = null!;

        // Document elements
        public DbSet<DocumentElement> DocumentElements { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User entity
            modelBuilder.Entity<User.User>(entity =>
            {
                entity.HasKey(u => u.Id);
                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.Email).IsRequired().HasMaxLength(255);
                entity.Property(u => u.Name).IsRequired().HasMaxLength(255);
                entity.Property(u => u.ExternalProvider).HasMaxLength(50);
                entity.Property(u => u.ExternalProviderId).HasMaxLength(255);
                entity.Property(u => u.ProfilePictureUrl).HasMaxLength(500);
                entity.Property(u => u.CreatedAt).IsRequired();
                entity.Property(u => u.UpdatedAt).IsRequired();
                
                // Subscription/Premium fields
                entity.Property(u => u.SubscriptionTier).IsRequired().HasDefaultValue(SubscriptionTier.Free);
                entity.Property(u => u.SubscriptionExpiresAt).IsRequired(false);
                entity.Property(u => u.StripeCustomerId).HasMaxLength(255);
                entity.Property(u => u.StripeSubscriptionId).HasMaxLength(255);
                
                // Ignore computed property
                entity.Ignore(u => u.IsSubscriptionActive);
                
                // User owns many Documents (cascade delete)
                entity.HasMany(u => u.Documents)
                    .WithOne()
                    .HasForeignKey(d => d.OwnerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Document hierarchy - Table Per Hierarchy (TPH) strategy
            modelBuilder.Entity<Document.Document>(entity =>
            {
                entity.HasKey(d => d.Id);
                entity.Property(d => d.Title).IsRequired().HasMaxLength(255);
                entity.Property(d => d.CreatedAt).IsRequired();
                entity.Property(d => d.UpdatedAt).IsRequired();
                
                // Discriminator for inheritance
                entity.HasDiscriminator<string>("DocumentType")
                    .HasValue<Warranty>("Warranty")
                    .HasValue<Contract>("Contract")
                    .HasValue<Invoice>("Invoice")
                    .HasValue<Certificate>("Certificate")
                    .HasValue<Receipt>("Receipt")
                    .HasValue<TemplatedDocument>("TemplatedDocument")
                    .HasValue<SimpleFileDocument>("SimpleFileDocument");

                // Document owns many Elements
                entity.HasMany(d => d.Elements)
                    .WithOne()
                    .HasForeignKey("DocumentId")
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Warranty-specific properties
            modelBuilder.Entity<Warranty>(entity =>
            {
                entity.Property(w => w.ProductName).IsRequired().HasMaxLength(255);
                entity.Property(w => w.Category).IsRequired().HasMaxLength(100);
                entity.Property(w => w.SerialNumber).HasMaxLength(100);
                entity.Property(w => w.WarrantyStart).IsRequired();
                entity.Property(w => w.ExpirationDate).IsRequired();
            });

            // Configure Contract-specific properties
            modelBuilder.Entity<Contract>(entity =>
            {
                entity.Property(c => c.ContractNumber).IsRequired().HasMaxLength(100);
                entity.Property(c => c.ContractType).IsRequired().HasMaxLength(100);
                entity.Property(c => c.PartyA).IsRequired().HasMaxLength(255);
                entity.Property(c => c.PartyB).IsRequired().HasMaxLength(255);
                entity.Property(c => c.StartDate).IsRequired();
                entity.Property(c => c.EndDate).IsRequired();
                entity.Property(c => c.Currency).HasMaxLength(10);
                entity.Property(c => c.Status).HasMaxLength(50);
                entity.Property(c => c.ContractValue).HasColumnType("decimal(18,2)");
            });

            // Configure Invoice-specific properties
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(100);
                entity.Property(i => i.SupplierName).IsRequired().HasMaxLength(255);
                entity.Property(i => i.CustomerName).IsRequired().HasMaxLength(255);
                entity.Property(i => i.IssueDate).IsRequired();
                entity.Property(i => i.DueDate).IsRequired();
                entity.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(i => i.TaxAmount).HasColumnType("decimal(18,2)");
                entity.Property(i => i.NetAmount).HasColumnType("decimal(18,2)");
                entity.Property(i => i.Currency).HasMaxLength(10).IsRequired();
                entity.Property(i => i.Status).HasMaxLength(50);
                entity.Property(i => i.PaymentMethod).HasMaxLength(50);
            });

            // Configure Certificate-specific properties
            modelBuilder.Entity<Certificate>(entity =>
            {
                entity.Property(c => c.CertificateNumber).IsRequired().HasMaxLength(100);
                entity.Property(c => c.CertificateType).IsRequired().HasMaxLength(100);
                entity.Property(c => c.HolderName).IsRequired().HasMaxLength(255);
                entity.Property(c => c.IssuingAuthority).IsRequired().HasMaxLength(255);
                entity.Property(c => c.IssueDate).IsRequired();
                entity.Property(c => c.ExpirationDate).IsRequired();
                entity.Property(c => c.Status).HasMaxLength(50);
                entity.Property(c => c.Scope).HasMaxLength(500);
                entity.Property(c => c.StandardReference).HasMaxLength(100);
            });

            // Configure SimpleFileDocument-specific properties
            modelBuilder.Entity<SimpleFileDocument>(entity =>
            {
                entity.Property(s => s.Category).IsRequired().HasMaxLength(100);
            });

            // Configure DocumentElement hierarchy - TPH strategy
            modelBuilder.Entity<DocumentElement>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Order).IsRequired();
                
                // Discriminator for element types
                entity.HasDiscriminator<string>("ElementType")
                    .HasValue<TextElement>("Text")
                    .HasValue<ImageElement>("Image")
                    .HasValue<FileElement>("File");
            });

            // Configure TextElement-specific properties
            modelBuilder.Entity<TextElement>(entity =>
            {
                entity.Property(t => t.Content).IsRequired();
            });

            // Configure ImageElement-specific properties
            modelBuilder.Entity<ImageElement>(entity =>
            {
                entity.Property(i => i.ImageUrl).IsRequired().HasMaxLength(500);
            });

            // Configure FileElement-specific properties
            modelBuilder.Entity<FileElement>(entity =>
            {
                entity.Property(f => f.FileUrl).IsRequired().HasMaxLength(500);
                entity.Property(f => f.FileName).IsRequired().HasMaxLength(255);
            });
        }
    }
}
