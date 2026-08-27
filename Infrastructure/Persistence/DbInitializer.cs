using CQRS_Demo.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Infrastructure.Persistence;

/// <summary>
/// Lớp khởi tạo CSDL SQLite và nạp dữ liệu mẫu ban đầu (Seed Data)
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext context, ILogger logger)
    {
        // Tự động khởi tạo file CSDL SQLite và bảng nếu chưa tồn tại
        var created = await context.Database.EnsureCreatedAsync();
        if (created)
        {
            logger.LogInformation("[Database] Đã khởi tạo file SQLite cqrs_practice.db thành công.");
        }

        // Kiểm tra xem đã có dữ liệu chưa
        if (!await context.Products.AnyAsync())
        {
            logger.LogInformation("[Database] Đang nạp dữ liệu mẫu (Seed Data) vào SQLite...");

            var sampleProducts = new List<Product>
            {
                new Product
                {
                    Id = Guid.NewGuid(),
                    Name = "Bàn phím cơ Keychron K2 Pro Wireless",
                    Sku = "PROD-KEY-001",
                    Price = 2150000m,
                    StockQuantity = 25,
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new Product
                {
                    Id = Guid.NewGuid(),
                    Name = "Chuột công thái học Logitech MX Master 3S",
                    Sku = "PROD-MOU-002",
                    Price = 2490000m,
                    StockQuantity = 12,
                    CreatedAt = DateTime.UtcNow.AddDays(-4)
                },
                new Product
                {
                    Id = Guid.NewGuid(),
                    Name = "Màn hình Dell UltraSharp U2723QE 4K IPS Black",
                    Sku = "PROD-MON-003",
                    Price = 13890000m,
                    StockQuantity = 8,
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new Product
                {
                    Id = Guid.NewGuid(),
                    Name = "Tai nghe chống ồn Sony WH-1000XM5",
                    Sku = "PROD-EAR-004",
                    Price = 6990000m,
                    StockQuantity = 18,
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Product
                {
                    Id = Guid.NewGuid(),
                    Name = "Đèn treo màn hình BenQ ScreenBar Plus",
                    Sku = "PROD-LGT-005",
                    Price = 3250000m,
                    StockQuantity = 5,
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                }
            };

            await context.Products.AddRangeAsync(sampleProducts);
            await context.SaveChangesAsync();

            logger.LogInformation("[Database] Đã nạp thành công 5 sản phẩm mẫu vào CSDL.");
        }
    }
}
