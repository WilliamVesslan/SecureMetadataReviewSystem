using Microsoft.EntityFrameworkCore;
using SecureMetadataReviewSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace SecureMetadataReviewSystem.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<MetadataRecord> MetadataRecords => Set<MetadataRecord>();
    public DbSet<MetadataField> MetadataFields => Set<MetadataField>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MetadataRecord>()
            .HasQueryFilter(record => !record.IsDeleted);

        modelBuilder.Entity<MetadataField>()
            .HasQueryFilter(field => !field.MetadataRecord.IsDeleted);

        modelBuilder.Entity<AuditLog>()
            .HasQueryFilter(log => !log.MetadataRecord.IsDeleted);
    }
}