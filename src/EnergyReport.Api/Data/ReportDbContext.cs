using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Api.Data;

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
            e.Property(x => x.Email).IsRequired();
            e.Property(x => x.Format).HasConversion<string>();
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.MeteringPoints)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());
        });
    }
}
