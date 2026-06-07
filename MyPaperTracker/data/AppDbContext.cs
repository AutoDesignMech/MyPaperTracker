using Microsoft.EntityFrameworkCore;

namespace MyPaperTracker.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        // Ép SQLite tự động tạo file database và tất cả các bảng nếu chưa tồn tại
        Database.EnsureCreated();
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Topic> Topics { get; set; }
    public DbSet<Paper> Papers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}