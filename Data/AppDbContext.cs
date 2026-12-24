using Core.Entities;
using Microsoft.EntityFrameworkCore;


namespace Core.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<RefreshTokenLog> RefreshTokenLogs { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);

            e.Property(u => u.UserName).HasMaxLength(100);
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.PhoneNumber).HasMaxLength(16);
            e.Property(u => u.PasswordHash).HasMaxLength(500);
            e.HasIndex(u => u.PhoneNumber).IsUnique();
            e.HasIndex(u => u.Email).IsUnique();

            e.HasQueryFilter(u => !u.Is_deleted);   // hides soft-deleted users
        });
    }
}