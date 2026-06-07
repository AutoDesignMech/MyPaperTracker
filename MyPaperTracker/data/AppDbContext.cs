using Microsoft.EntityFrameworkCore;

namespace MyPaperTracker.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Topic> Topics { get; set; }
    public DbSet<Paper> Papers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Seed sẵn 1 chủ đề để test cho nhanh
        modelBuilder.Entity<Topic>().HasData(
            new Topic { Id = 1, Name = "Machine Learning" }
        );
    }
}