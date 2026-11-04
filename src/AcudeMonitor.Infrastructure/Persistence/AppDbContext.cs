using AcudeMonitor.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcudeMonitor.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public DbSet<Survey> Surveys { get; set; } = null!;
    public DbSet<Reservoir> Reservoirs { get; set; } = null!;
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
