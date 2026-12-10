using DocumentManagement.Api.Models;
using DocumentManagement.Api.Models.Enums;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<ApprovalAction> ApprovalActions => Set<ApprovalAction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DuplicateMatch> DuplicateMatches => Set<DuplicateMatch>();
    public DbSet<ExtractionResult> ExtractionResults => Set<ExtractionResult>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(18, 2);
        builder.Properties<DocumentType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<DocumentStatus>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ProcessingStatus>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ApprovalStage>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ApprovalDecision>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<DuplicateMatchType>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
            .Property(u => u.FullName).HasMaxLength(150);

        builder.Entity<Document>(e =>
        {
            e.Property(d => d.FileName).HasMaxLength(260);
            e.Property(d => d.ContentType).HasMaxLength(100);
            e.Property(d => d.FileHash).HasMaxLength(64);
            e.Property(d => d.StorageKey).HasMaxLength(500);
            e.Property(d => d.VendorName).HasMaxLength(200);
            e.Property(d => d.NormalizedVendorName).HasMaxLength(200);
            e.Property(d => d.InvoiceNumber).HasMaxLength(100);
            e.Property(d => d.NormalizedInvoiceNumber).HasMaxLength(100);
            e.Property(d => d.Version).IsRowVersion();

            e.HasIndex(d => d.FileHash);
            e.HasIndex(d => new { d.NormalizedVendorName, d.NormalizedInvoiceNumber });
            e.HasIndex(d => new { d.Status, d.CurrentApprovalStage });

            e.HasOne(d => d.UploadedBy).WithMany()
                .HasForeignKey(d => d.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApprovalAction>(e =>
        {
            e.Property(a => a.Comment).HasMaxLength(1000);

            // One decision per stage in each submission
            e.HasIndex(a => new { a.DocumentId, a.SubmissionNumber, a.ApprovalStage })
                .IsUnique();

            // Separation of duties: one approval per user in each submission
            e.HasIndex(a => new { a.DocumentId, a.SubmissionNumber, a.UserId })
                .IsUnique()
                .HasFilter("\"Action\" = 'Approved'");

            e.HasOne(a => a.Document).WithMany(d => d.ApprovalActions)
                .HasForeignKey(a => a.DocumentId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(a => a.User).WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.Property(a => a.Action).HasMaxLength(100);
            e.Property(a => a.Details).HasMaxLength(2000);
            e.HasIndex(a => a.DocumentId);
        });

        builder.Entity<Notification>(e =>
        {
            e.Property(n => n.Message).HasMaxLength(500);
            e.HasIndex(n => new { n.UserId, n.IsRead });
        });

        builder.Entity<DuplicateMatch>(e =>
        {
            e.HasOne(m => m.Document).WithMany()
                .HasForeignKey(m => m.DocumentId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(m => m.MatchedDocument).WithMany()
                .HasForeignKey(m => m.MatchedDocumentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ExtractionResult>(e =>
        {
            e.Property(x => x.ModelName).HasMaxLength(100);
            e.Property(x => x.RawJson).HasColumnType("jsonb");
            e.Property(x => x.ErrorMessage).HasMaxLength(1000);

            e.HasOne(x => x.Document).WithMany()
                .HasForeignKey(x => x.DocumentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}