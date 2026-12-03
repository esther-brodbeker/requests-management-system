using Domain.Entities;
using Infrastructure.Persistence.Converters;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<StatusHistory> StatusHistory => Set<StatusHistory>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Applies to every DateTime property in the model.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Schema follows docs/database-design.md.
        // Enums with a byte underlying type map to tinyint, and DateTime maps to datetime2 by default.
        modelBuilder.Entity<Request>(entity =>
        {
            entity.ToTable("Requests");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Title).HasMaxLength(Request.TitleMaxLength).IsRequired();
            entity.Property(r => r.OrganizationName).HasMaxLength(Request.OrganizationNameMaxLength).IsRequired();
            entity.Property(r => r.AssignedTo).HasMaxLength(Request.AssignedToMaxLength);

            // rowversion column: SQL Server updates it on every write,
            // and EF Core adds it to the WHERE clause of UPDATE statements.
            entity.Property(r => r.RowVersion).IsRowVersion();

            entity.HasIndex(r => new { r.Status, r.CreatedAt })
                .IsDescending(false, true)
                .HasDatabaseName("IX_Requests_Status_CreatedAt");

            entity.HasIndex(r => new { r.AssignedTo, r.Status })
                .HasDatabaseName("IX_Requests_AssignedTo_Status");

            entity.HasIndex(r => r.OrganizationName)
                .HasDatabaseName("IX_Requests_OrganizationName");

            entity.HasIndex(r => r.CreatedAt)
                .HasDatabaseName("IX_Requests_CreatedAt");
        });

        modelBuilder.Entity<StatusHistory>(entity =>
        {
            entity.ToTable("StatusHistory");
            entity.HasKey(h => h.Id);

            entity.Property(h => h.ChangedBy).HasMaxLength(Domain.Entities.StatusHistory.ChangedByMaxLength).IsRequired();

            // Restrict instead of the default cascade: deleting a request
            // must not silently delete its audit history.
            entity.HasOne(h => h.Request)
                .WithMany(r => r.StatusHistory)
                .HasForeignKey(h => h.RequestId)
                .OnDelete(DeleteBehavior.Restrict);

            // Also serves the foreign key, so EF Core does not add a separate RequestId index.
            entity.HasIndex(h => new { h.RequestId, h.ChangedAt })
                .HasDatabaseName("IX_StatusHistory_RequestId_ChangedAt");
        });
    }
}
