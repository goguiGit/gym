using Microsoft.EntityFrameworkCore;

namespace GymMarket.Infrastructure;

public class GymMarketDbContext(DbContextOptions<GymMarketDbContext> options) : DbContext(options)
{
    public DbSet<Muscle> Muscles => Set<Muscle>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<ExerciseMedia> ExerciseMedia => Set<ExerciseMedia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Exercise>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).UseCollation("Latin1_General_CI_AI");
            e.Property(x => x.Language).HasMaxLength(2);
            e.Property(x => x.Level).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.SourceUrl).HasMaxLength(500);
            e.Property(x => x.License).HasMaxLength(50);
            e.Property(x => x.LicenseAuthor).HasMaxLength(200);
            e.HasIndex(x => x.Name);
            e.HasIndex(x => new { x.Source, x.SourceId }).IsUnique().HasFilter("[SourceId] IS NOT NULL");
            e.HasOne(x => x.Equipment).WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MainMuscle).WithMany().HasForeignKey(x => x.MainMuscleId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.SecondaryMuscles).WithOne().HasForeignKey(s => s.ExerciseId);
            e.HasMany(x => x.Media).WithOne().HasForeignKey(m => m.ExerciseId);
        });

        modelBuilder.Entity<ExerciseSecondaryMuscle>(e =>
        {
            e.HasKey(s => new { s.ExerciseId, s.MuscleId });
            e.HasOne(s => s.Muscle).WithMany().HasForeignKey(s => s.MuscleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExerciseMedia>(e =>
        {
            e.Property(m => m.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(m => m.ContentType).HasMaxLength(50);
            e.Property(m => m.SourceUrl).HasMaxLength(500);
            e.Property(m => m.License).HasMaxLength(50);
            e.Property(m => m.LicenseAuthor).HasMaxLength(200);
            e.HasIndex(m => new { m.ExerciseId, m.Kind });
        });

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
