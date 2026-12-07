using Microsoft.EntityFrameworkCore;

namespace EnergyReport.EmailService.Data;

public class ReportDbContext : DbContext
{
    public ReportDbContext(DbContextOptions<ReportDbContext> options) : base(options)
    {
    }

    public DbSet<Report> Reports => Set<Report>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Report>(e =>
        {
            e.HasKey(x => x.ReportId);
            e.Property(x => x.Format).HasConversion<string>();
        });
    }
}
