using CQRS_Demo.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext kết nối với SQLite database
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Name)
                  .IsRequired()
                  .HasMaxLength(200);

            entity.Property(e => e.Sku)
                  .IsRequired()
                  .HasMaxLength(50);

            // Ràng buộc Unique cho SKU
            entity.HasIndex(e => e.Sku)
                  .IsUnique();

            entity.Property(e => e.Price)
                  .HasConversion<double>(); // SQLite lưu số thực tốt nhất qua float/double conversion cho EF Core
        });
    }
}
