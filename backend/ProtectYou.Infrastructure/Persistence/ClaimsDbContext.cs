using Microsoft.EntityFrameworkCore;
using ProtectYou.Domain.Claims;

namespace ProtectYou.Infrastructure.Persistence;

public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var claim = modelBuilder.Entity<Claim>();
        claim.ToTable("Claims");
        claim.HasKey(item => item.Id);
        claim.Property(item => item.Id).ValueGeneratedNever();
        claim.HasIndex(item => item.ClaimNumber).IsUnique();
        claim.Property(item => item.ClaimNumber).HasMaxLength(32).IsRequired();
        claim.Property(item => item.ClaimantName).HasMaxLength(160).IsRequired();
        claim.Property(item => item.PolicyNumber).HasMaxLength(80).IsRequired();
        claim.Property(item => item.ClaimType).HasMaxLength(80).IsRequired();
        claim.Property(item => item.Market).HasMaxLength(80).IsRequired();
        claim.Property(item => item.Description).HasMaxLength(4000).IsRequired();
        claim.Property(item => item.EstimatedLiability).HasPrecision(18, 2);
        claim.Property(item => item.Status).HasConversion<string>().HasMaxLength(24);
        claim.Property(item => item.AssignedRepairer).HasMaxLength(160);
        claim.HasMany(item => item.Processes).WithOne().HasForeignKey(item => item.ClaimId).OnDelete(DeleteBehavior.Cascade);
        claim.HasMany(item => item.Attachments).WithOne().HasForeignKey(item => item.ClaimId).OnDelete(DeleteBehavior.Cascade);
        claim.HasMany(item => item.Messages).WithOne().HasForeignKey(item => item.ClaimId).OnDelete(DeleteBehavior.Cascade);
        claim.HasMany(item => item.AuditEntries).WithOne().HasForeignKey(item => item.ClaimId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClaimProcess>().ToTable("ClaimProcesses");
        modelBuilder.Entity<ClaimProcess>().Property(item => item.Id).ValueGeneratedNever();
        modelBuilder.Entity<ClaimProcess>().Property(item => item.Name).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<ClaimProcess>().Property(item => item.Notes).HasMaxLength(2000);

        modelBuilder.Entity<ClaimAttachment>().ToTable("ClaimAttachments");
        modelBuilder.Entity<ClaimAttachment>().Property(item => item.Id).ValueGeneratedNever();
        modelBuilder.Entity<ClaimAttachment>().Property(item => item.FileName).HasMaxLength(255).IsRequired();
        modelBuilder.Entity<ClaimAttachment>().Property(item => item.StorageKey).HasMaxLength(256).IsRequired();
        modelBuilder.Entity<ClaimAttachment>().Property(item => item.ContentType).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<ClaimAttachment>().Property(item => item.UploadedBy).HasMaxLength(160).IsRequired();

        modelBuilder.Entity<ClaimMessage>().ToTable("ClaimMessages");
        modelBuilder.Entity<ClaimMessage>().Property(item => item.Id).ValueGeneratedNever();
        modelBuilder.Entity<ClaimMessage>().Property(item => item.SenderName).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<ClaimMessage>().Property(item => item.SenderRole).HasMaxLength(48).IsRequired();
        modelBuilder.Entity<ClaimMessage>().Property(item => item.Body).HasMaxLength(4000).IsRequired();

        modelBuilder.Entity<ClaimAudit>().ToTable("ClaimAuditEntries");
        modelBuilder.Entity<ClaimAudit>().Property(item => item.Id).ValueGeneratedNever();
        modelBuilder.Entity<ClaimAudit>().Property(item => item.Actor).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<ClaimAudit>().Property(item => item.Action).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<ClaimAudit>().Property(item => item.Details).HasMaxLength(2000).IsRequired();
    }
}
