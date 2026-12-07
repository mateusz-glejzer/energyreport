using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Orchestrator.Data;

public class OrchestratorDbContext : DbContext
{
    public OrchestratorDbContext(DbContextOptions<OrchestratorDbContext> options) : base(options)
    {
    }

    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ReportAuditEntry> AuditEntries => Set<ReportAuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Report>(e =>
        {
            e.HasKey(x => x.ReportId);
            e.Property(x => x.Email).IsRequired();
            e.Property(x => x.Format).HasConversion<string>();
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.MeteringPoints)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());
        });

        modelBuilder.Entity<ReportAuditEntry>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.EventType).IsRequired();
            e.HasIndex(x => new { x.ReportId, x.OccurredAt });
        });
    }
}
