using Microsoft.EntityFrameworkCore;

namespace GymMarket.Api.Data;

public class GymMarketDbContext(DbContextOptions<GymMarketDbContext> options) : DbContext(options)
{
    public DbSet<Muscle> Muscles => Set<Muscle>();
    public DbSet<Equipment> Equipment => Set<Equipment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Muscle>(e =>
        {
            e.Property(m => m.Name).HasMaxLength(100);
            e.HasIndex(m => m.Name).IsUnique();
            e.HasIndex(m => m.WgerId).IsUnique();
            e.HasData(SeedData.Muscles);
        });

        modelBuilder.Entity<Equipment>(e =>
        {
            e.Property(q => q.Name).HasMaxLength(100);
            e.HasIndex(q => q.Name).IsUnique();
            e.HasIndex(q => q.WgerId).IsUnique();
            e.HasData(SeedData.Equipment);
        });
    }
}
