using System.Globalization;
using CQRS_Demo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Infrastructure.Persistence;

public static class DbInitializer
{
    private static readonly CultureInfo VnCulture = new("vi-VN");

    public static async Task InitializeAsync(WriteDbContext writeContext, ReadDbContext readContext, ILogger logger)
    {
        var writeCreated = await writeContext.Database.EnsureCreatedAsync();
        var readCreated = await readContext.Database.EnsureCreatedAsync();

        if (writeCreated) logger.LogInformation("[Write DB] Khởi tạo write_cqrs.db thành công.");
        if (readCreated) logger.LogInformation("[Read DB] Khởi tạo read_cqrs.db thành công.");

        if (!await writeContext.Products.AnyAsync())
        {
            logger.LogInformation("[Seeder] Nạp 12 sản phẩm khởi đầu vào Write DB & Read DB...");

            var sampleProducts = new List<Product>
            {
                new() { Id = Guid.NewGuid(), Name = "Bàn phím cơ Keychron K2 Pro Wireless", Sku = "SKU-KEY-000001", Category = "Bàn phím cơ & Chuột", Price = 2150000m, StockQuantity = 25, CreatedAt = DateTime.UtcNow.AddDays(-10) },
                new() { Id = Guid.NewGuid(), Name = "Chuột công thái học Logitech MX Master 3S", Sku = "SKU-LOG-000002", Category = "Bàn phím cơ & Chuột", Price = 2490000m, StockQuantity = 12, CreatedAt = DateTime.UtcNow.AddDays(-9) },
                new() { Id = Guid.NewGuid(), Name = "Màn hình Dell UltraSharp U2723QE 4K IPS Black", Sku = "SKU-DEL-000003", Category = "Màn hình hiển thị", Price = 13890000m, StockQuantity = 8, CreatedAt = DateTime.UtcNow.AddDays(-8) },
                new() { Id = Guid.NewGuid(), Name = "Tai nghe chống ồn Sony WH-1000XM5 Silver", Sku = "SKU-SON-000004", Category = "Âm thanh & Tai nghe", Price = 6990000m, StockQuantity = 18, CreatedAt = DateTime.UtcNow.AddDays(-7) },
                new() { Id = Guid.NewGuid(), Name = "Đèn treo màn hình BenQ ScreenBar Plus", Sku = "SKU-BEN-000005", Category = "Phụ kiện & Cáp sạc", Price = 3250000m, StockQuantity = 4, CreatedAt = DateTime.UtcNow.AddDays(-6) },
                new() { Id = Guid.NewGuid(), Name = "MacBook Pro 16 M3 Max 36GB/1TB Space Black", Sku = "SKU-APP-000006", Category = "Laptop & Máy tính", Price = 79990000m, StockQuantity = 3, CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new() { Id = Guid.NewGuid(), Name = "iPhone 15 Pro Max 256GB Titan Tự Nhiên", Sku = "SKU-APP-000007", Category = "Điện thoại & Tablet", Price = 29490000m, StockQuantity = 15, CreatedAt = DateTime.UtcNow.AddDays(-4) },
                new() { Id = Guid.NewGuid(), Name = "Loa Bluetooth Marshall Stanmore III Black", Sku = "SKU-MAR-000008", Category = "Âm thanh & Tai nghe", Price = 8990000m, StockQuantity = 7, CreatedAt = DateTime.UtcNow.AddDays(-3) },
                new() { Id = Guid.NewGuid(), Name = "iPad Pro 11 inch M4 OLED 256GB WiFi", Sku = "SKU-APP-000009", Category = "Điện thoại & Tablet", Price = 27900000m, StockQuantity = 9, CreatedAt = DateTime.UtcNow.AddDays(-2) },
                new() { Id = Guid.NewGuid(), Name = "Tay cầm chơi game Sony DualSense Edge", Sku = "SKU-SON-000010", Category = "Phụ kiện & Cáp sạc", Price = 4990000m, StockQuantity = 0, CreatedAt = DateTime.UtcNow.AddDays(-1) },
                new() { Id = Guid.NewGuid(), Name = "Dock sạc Anker Prime 6-in-1 GaN 200W", Sku = "SKU-ANK-000011", Category = "Phụ kiện & Cáp sạc", Price = 2190000m, StockQuantity = 30, CreatedAt = DateTime.UtcNow.AddHours(-12) },
                new() { Id = Guid.NewGuid(), Name = "Màn hình cong Samsung Odyssey Neo G9 49 inch", Sku = "SKU-SAM-000012", Category = "Màn hình hiển thị", Price = 38900000m, StockQuantity = 2, CreatedAt = DateTime.UtcNow.AddHours(-6) }
            };

            await writeContext.Products.AddRangeAsync(sampleProducts);
            await writeContext.SaveChangesAsync();

            var readModels = sampleProducts.Select(p =>
            {
                var stockStatus = p.StockQuantity <= 0 ? "OutOfStock" : (p.StockQuantity <= 5 ? "LowStock" : "InStock");
                var badgeText = p.StockQuantity <= 0 ? "Hết hàng" : (p.StockQuantity <= 5 ? $"Sắp hết ({p.StockQuantity})" : $"Còn hàng ({p.StockQuantity})");
                return new ProductReadModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Sku = p.Sku,
                    Category = p.Category,
                    Price = p.Price,
                    FormattedPrice = p.Price.ToString("N0", VnCulture) + " đ",
                    StockQuantity = p.StockQuantity,
                    StockStatus = stockStatus,
                    StockBadgeText = badgeText,
                    SearchVector = $"{p.Name} {p.Sku} {p.Category}".ToLowerInvariant(),
                    CreatedAt = p.CreatedAt,
                    LastSyncedAt = DateTime.UtcNow
                };
            });

            await readContext.Products.AddRangeAsync(readModels);
            await readContext.SaveChangesAsync();

            logger.LogInformation("[Seeder] Đã nạp thành công 12 sản phẩm khởi tạo vào cả 2 CSDL.");
        }
    }
}
