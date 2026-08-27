using CQRS_Demo.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Infrastructure.Persistence;

/// <summary>
/// READ DATABASE CONTEXT (read_cqrs.db)
/// Chuyên trách cho QUERY Side.
/// Đã được tối ưu hóa Composite Index chuyên dụng cho Keyset Pagination: (CreatedAt DESC, Id DESC).
/// </summary>
public class ReadDbContext : DbContext
{
    public ReadDbContext(DbContextOptions<ReadDbContext> options) : base(options)
    {
    }

    public DbSet<ProductReadModel> Products => Set<ProductReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProductReadModel>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Sku).HasMaxLength(50);
            entity.Property(e => e.Category).HasMaxLength(100);
            entity.Property(e => e.FormattedPrice).HasMaxLength(50);
            entity.Property(e => e.StockStatus).HasMaxLength(20);
            entity.Property(e => e.StockBadgeText).HasMaxLength(50);

            // 1. COMPOSITE INDEX CHO KEYSET (SEEK) PAGINATION: (CreatedAt DESC, Id DESC)
            entity.HasIndex(e => new { e.CreatedAt, e.Id })
                  .HasDatabaseName("IX_Products_Keyset_CreatedAt_Id");

            // 2. CÁC INDEX CHO TÌM KIẾM VÀ LỌC NHANH
            entity.HasIndex(e => e.SearchVector).HasDatabaseName("IX_Products_SearchVector");
            entity.HasIndex(e => e.StockStatus).HasDatabaseName("IX_Products_StockStatus");
            entity.HasIndex(e => e.Category).HasDatabaseName("IX_Products_Category");
            entity.HasIndex(e => e.CreatedAt).HasDatabaseName("IX_Products_CreatedAt");

            entity.Property(e => e.Price)
                  .HasConversion<double>();
        });
    }
}
