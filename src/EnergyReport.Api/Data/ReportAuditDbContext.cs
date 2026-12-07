using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Api.Data;

public class ReportAuditDbContext : DbContext
{
    public ReportAuditDbContext(DbContextOptions<ReportAuditDbContext> options) : base(options)
    {
    }

    public DbSet<ReportAuditEntry> AuditEntries => Set<ReportAuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReportAuditEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.EventType).IsRequired();
            e.HasIndex(x => new { x.ReportId, x.OccurredAt });
        });
    }
}
