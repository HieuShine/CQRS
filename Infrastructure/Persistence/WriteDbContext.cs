using CQRS_Demo.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Infrastructure.Persistence;

/// <summary>
/// WRITE DATABASE CONTEXT (write_cqrs.db)
/// Chuyên trách cho COMMAND Side (Create, Update, Delete).
/// Chứa dữ liệu chuẩn hóa, bảo vệ toàn vẹn nghiệp vụ và Unique Index.
/// </summary>
public class WriteDbContext : DbContext
{
    public WriteDbContext(DbContextOptions<WriteDbContext> options) : base(options)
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

            entity.Property(e => e.Category)
                  .HasMaxLength(100);

            // Ràng buộc Unique cho SKU
            entity.HasIndex(e => e.Sku)
                  .IsUnique();

            entity.Property(e => e.Price)
                  .HasConversion<double>();
        });
    }
}
