using Dispatch.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Dispatch.EntityFramework;

public class DispatchDbContext(DbContextOptions<DispatchDbContext> options) : DbContext(options)
{
    public DbSet<JobDefinition> JobDefinitions => Set<JobDefinition>();
    public DbSet<WorkerHealthRecord> WorkerHealthRecords => Set<WorkerHealthRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JobDefinition>(b =>
        {
            b.HasKey(j => j.Id);
            b.Property(j => j.Id).ValueGeneratedNever();
            b.HasIndex(j => j.Status);
            b.ToTable("JobDefinitions");
        });

        modelBuilder.Entity<WorkerHealthRecord>(b =>
        {
            b.HasKey(w => w.WorkerId);
            b.Property(w => w.WorkerId).ValueGeneratedNever();
            b.ToTable("WorkerHealthRecords");
        });
    }
}
