using Microsoft.EntityFrameworkCore;
using WarrancyBackend.User;
using WarrancyBackend.Document;
using WarrancyBackend.Document.Type;
using WarrancyBackend.Document.Element;
using WarrancyBackend.Document.Template;
using WarrancyBackend.Notification;
using WarrancyBackend.SupportTicket;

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
        
        // Templates
        public DbSet<DocumentTemplate> Templates { get; set; } = null!;
        public DbSet<TemplateField> TemplateFields { get; set; } = null!;

        // Notifications
        public DbSet<Notification.Notification> Notifications { get; set; } = null!;
        public DbSet<NotificationPreference> NotificationPreferences { get; set; } = null!;

        // Support Tickets
        public DbSet<SupportTicket.SupportTicket> SupportTickets { get; set; } = null!;

        // Backend-issued refresh tokens (long-lived, independent of Entra CIAM session)
        public DbSet<User.RefreshToken> RefreshTokens { get; set; } = null!;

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
                
                // Storage tracking
                entity.Property(u => u.StorageUsedBytes).IsRequired().HasDefaultValue(0L);
                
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
                entity.Property(w => w.StoreName).HasMaxLength(255);
                entity.Property(w => w.Notes).HasMaxLength(2000);
            });

            // Configure Contract-specific properties
            modelBuilder.Entity<Contract>(entity =>
            {
                entity.Property(c => c.ContractNumber).HasMaxLength(100);
                entity.Property(c => c.ContractType).IsRequired().HasMaxLength(100);
                entity.Property(c => c.PartyA).HasMaxLength(255);
                entity.Property(c => c.PartyB).HasMaxLength(255);
                entity.Property(c => c.StartDate).IsRequired();
                entity.Property(c => c.EndDate).IsRequired();
                entity.Property(c => c.Currency).HasMaxLength(10);
                entity.Property(c => c.Status).HasMaxLength(50);
                entity.Property(c => c.ContractValue).HasColumnType("decimal(18,2)");
                entity.Property(c => c.Notes).HasMaxLength(2000);
            });

            // Configure Invoice-specific properties
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.Property(i => i.InvoiceNumber).HasMaxLength(100);
                entity.Property(i => i.SupplierName).IsRequired().HasMaxLength(255);
                entity.Property(i => i.CustomerName).HasMaxLength(255);
                entity.Property(i => i.IssueDate).IsRequired();
                entity.Property(i => i.DueDate).IsRequired();
                entity.Property(i => i.TotalAmount).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(i => i.TaxAmount).HasColumnType("decimal(18,2)");
                entity.Property(i => i.Currency).HasMaxLength(10).IsRequired();
                entity.Property(i => i.Status).HasMaxLength(50);
                entity.Property(i => i.PaymentMethod).HasMaxLength(50);
                entity.Property(i => i.Notes).HasMaxLength(2000);
            });

            // Configure Certificate-specific properties
            modelBuilder.Entity<Certificate>(entity =>
            {
                entity.Property(c => c.CertificateNumber).HasMaxLength(100);
                entity.Property(c => c.CertificateType).IsRequired().HasMaxLength(100);
                entity.Property(c => c.HolderName).HasMaxLength(255);
                entity.Property(c => c.IssuingAuthority).IsRequired().HasMaxLength(255);
                entity.Property(c => c.IssueDate).IsRequired();
                entity.Property(c => c.ExpirationDate).IsRequired();
                entity.Property(c => c.Status).HasMaxLength(50);
                entity.Property(c => c.Scope).HasMaxLength(500);
                entity.Property(c => c.StandardReference).HasMaxLength(100);
                entity.Property(c => c.Notes).HasMaxLength(2000);
            });

            // Configure SimpleFileDocument-specific properties
            modelBuilder.Entity<SimpleFileDocument>(entity =>
            {
                entity.Property(s => s.Category).HasMaxLength(100);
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
                entity.Property(i => i.AttachmentCategory).IsRequired().HasMaxLength(50).HasDefaultValue("document");
            });

            // Configure FileElement-specific properties
            modelBuilder.Entity<FileElement>(entity =>
            {
                entity.Property(f => f.FileUrl).IsRequired().HasMaxLength(500);
                entity.Property(f => f.FileName).IsRequired().HasMaxLength(255);
                entity.Property(f => f.AttachmentCategory).IsRequired().HasMaxLength(50).HasDefaultValue("document");
            });

            // Configure DocumentTemplate entity
            modelBuilder.Entity<DocumentTemplate>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Name).IsRequired().HasMaxLength(200);
                entity.Property(t => t.Description).HasMaxLength(500);
                entity.Property(t => t.OwnerId).IsRequired();
                entity.Property(t => t.CreatedAt).IsRequired();
                entity.Property(t => t.UpdatedAt).IsRequired();
                entity.Property(t => t.IsShared).IsRequired().HasDefaultValue(false);
                
                // Template owns many TemplateFields (cascade delete)
                entity.HasMany(t => t.Fields)
                    .WithOne()
                    .HasForeignKey(f => f.TemplateId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure TemplateField entity
            modelBuilder.Entity<TemplateField>(entity =>
            {
                entity.HasKey(f => f.Id);
                entity.Property(f => f.FieldName).IsRequired().HasMaxLength(100);
                entity.Property(f => f.FieldLabel).IsRequired().HasMaxLength(200);
                entity.Property(f => f.Type).IsRequired();
                entity.Property(f => f.IsRequired).IsRequired();
                entity.Property(f => f.Order).IsRequired();
                entity.Property(f => f.DefaultValue).HasMaxLength(500);
                entity.Property(f => f.TemplateId).IsRequired();
                
                // Store FieldOptions as JSON
                entity.OwnsOne(f => f.Options, options =>
                {
                    options.ToJson();
                });
            });

            // Configure TemplatedDocument-specific properties
            modelBuilder.Entity<TemplatedDocument>(entity =>
            {
                entity.Property(t => t.TemplateName).IsRequired().HasMaxLength(200);
                entity.Property(t => t.TemplateId).IsRequired(false);
                
                // Optional relationship to DocumentTemplate
                entity.HasOne<DocumentTemplate>()
                    .WithMany()
                    .HasForeignKey(t => t.TemplateId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure Notification entity
            modelBuilder.Entity<Notification.Notification>(entity =>
            {
                entity.HasKey(n => n.Id);
                entity.Property(n => n.UserId).IsRequired();
                entity.Property(n => n.Type).IsRequired();
                entity.Property(n => n.Priority).IsRequired().HasDefaultValue(NotificationPriority.Normal);
                entity.Property(n => n.Title).IsRequired().HasMaxLength(255);
                entity.Property(n => n.Message).IsRequired().HasMaxLength(1000);
                entity.Property(n => n.IsRead).IsRequired().HasDefaultValue(false);
                entity.Property(n => n.CreatedAt).IsRequired();
                entity.Property(n => n.ReadAt).IsRequired(false);
                entity.Property(n => n.ExpiresAt).IsRequired(false);
                entity.Property(n => n.RelatedDocumentId).IsRequired(false);
                entity.Ignore(n => n.DocumentImageUrl); // enriched live in NotificationService, never stored

                entity.HasIndex(n => new { n.UserId, n.IsRead });
                entity.HasIndex(n => n.CreatedAt);

                entity.HasOne<User.User>()
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure NotificationPreference entity
            modelBuilder.Entity<NotificationPreference>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.UserId).IsRequired();
                entity.Property(p => p.NotificationType).IsRequired();
                entity.Property(p => p.IsEnabled).IsRequired().HasDefaultValue(true);
                entity.Property(p => p.ReminderDays).HasMaxLength(100).HasDefaultValue("30,14,1");
                entity.Property(p => p.PushEnabled).IsRequired().HasDefaultValue(true);

                entity.HasIndex(p => p.UserId);

                entity.HasOne<User.User>()
                    .WithMany()
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure SupportTicket entity
            modelBuilder.Entity<SupportTicket.SupportTicket>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.Property(t => t.UserId).IsRequired();
                entity.Property(t => t.UserName).IsRequired().HasMaxLength(255);
                entity.Property(t => t.UserEmail).IsRequired().HasMaxLength(255);
                entity.Property(t => t.Message).IsRequired().HasMaxLength(500);
                entity.Property(t => t.AppVersion).HasMaxLength(20);
                entity.Property(t => t.Platform).HasMaxLength(100);
                entity.Property(t => t.ScreenshotUrl).HasMaxLength(500);
                entity.Property(t => t.CreatedAt).IsRequired();

                entity.HasIndex(t => t.UserId);
                entity.HasIndex(t => t.CreatedAt);

                entity.HasOne<User.User>()
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure RefreshToken entity
            modelBuilder.Entity<User.RefreshToken>(entity =>
            {
                entity.HasKey(r => r.Id);
                entity.Property(r => r.UserId).IsRequired();
                entity.Property(r => r.TokenHash).IsRequired().HasMaxLength(128);
                entity.Property(r => r.ExpiresAt).IsRequired();
                entity.Property(r => r.CreatedAt).IsRequired();
                entity.Property(r => r.RevokedAt).IsRequired(false);
                entity.Property(r => r.DeviceInfo).HasMaxLength(200);
                entity.Ignore(r => r.IsActive);

                entity.HasIndex(r => r.TokenHash).IsUnique();
                entity.HasIndex(r => r.UserId);

                entity.HasOne<User.User>()
                    .WithMany()
                    .HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
