using System.Diagnostics;
using System.Globalization;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Domain.Entities;
using CQRS_Demo.Features.Products.Events;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Commands.SeedBulk;

public class SeedBulkProductsCommandHandler : IRequestHandler<SeedBulkProductsCommand, SeedBulkResult>
{
    private readonly WriteDbContext _writeContext;
    private readonly ReadDbContext _readContext;
    private readonly IPublisher _publisher;
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<SeedBulkProductsCommandHandler> _logger;
    private static readonly CultureInfo VnCulture = new("vi-VN");

    private static readonly string[] Categories = new[]
    {
        "Laptop & Máy tính", "Điện thoại & Tablet", "Màn hình hiển thị",
        "Bàn phím cơ & Chuột", "Âm thanh & Tai nghe", "Phụ kiện & Cáp sạc", "Thiết bị văn phòng"
    };

    private static readonly string[] Brands = new[]
    {
        "Apple", "Dell", "Sony", "Logitech", "Keychron", "Samsung", "Asus", "Lenovo", "LG", "Anker", "Razer", "Marshall"
    };

    private static readonly string[] ProductBases = new[]
    {
        "Pro Max Edition", "Ultra Wireless", "Studio Series", "Gaming X", "Carbon Core", "Ergo Comfort",
        "Plus 4K", "Master Edition", "Elite v2", "Prime Edition", "Neo Edition"
    };

    public SeedBulkProductsCommandHandler(
        WriteDbContext writeContext,
        ReadDbContext readContext,
        IPublisher publisher,
        IActivityLogService activityLog,
        ILogger<SeedBulkProductsCommandHandler> logger)
    {
        _writeContext = writeContext;
        _readContext = readContext;
        _publisher = publisher;
        _activityLog = activityLog;
        _logger = logger;
    }

    public async Task<SeedBulkResult> Handle(SeedBulkProductsCommand request, CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();

        if (request.ClearExisting)
        {
            _writeContext.Products.RemoveRange(_writeContext.Products);
            _readContext.Products.RemoveRange(_readContext.Products);
            await _writeContext.SaveChangesAsync(cancellationToken);
            await _readContext.SaveChangesAsync(cancellationToken);
        }

        var random = new Random();
        var currentWriteCount = await _writeContext.Products.CountAsync(cancellationToken);
        var writeList = new List<Product>(request.Count);
        var readList = new List<ProductReadModel>(request.Count);

        for (int i = 1; i <= request.Count; i++)
        {
            var brand = Brands[random.Next(Brands.Length)];
            var baseName = ProductBases[random.Next(ProductBases.Length)];
            var category = Categories[random.Next(Categories.Length)];
            var index = currentWriteCount + i;

            var name = $"{brand} {category.Split('&')[0].Trim()} {baseName} #{index}";
            var sku = $"SKU-{brand.ToUpperInvariant().Substring(0, Math.Min(3, brand.Length))}-{index:D6}";
            var price = (decimal)(random.Next(15, 450) * 100000);
            var stock = random.Next(0, 85);
            var createdAt = DateTime.UtcNow.AddDays(-random.Next(1, 180)).AddMinutes(random.Next(1, 1440));

            var writeProduct = new Product
            {
                Id = Guid.NewGuid(),
                Name = name,
                Sku = sku,
                Category = category,
                Price = price,
                StockQuantity = stock,
                Description = $"Sản phẩm chính hãng {brand}, thế hệ mới với hiệu năng tối ưu.",
                CreatedAt = createdAt,
                Version = 1
            };

            var stockStatus = stock <= 0 ? "OutOfStock" : (stock <= 5 ? "LowStock" : "InStock");
            var badgeText = stock <= 0 ? "Hết hàng" : (stock <= 5 ? $"Sắp hết ({stock})" : $"Còn hàng ({stock})");
            var formattedPrice = price.ToString("N0", VnCulture) + " đ";
            var searchVector = $"{name} {sku} {category}".ToLowerInvariant();

            var readProduct = new ProductReadModel
            {
                Id = writeProduct.Id,
                Name = name,
                Sku = sku,
                Category = category,
                Price = price,
                FormattedPrice = formattedPrice,
                StockQuantity = stock,
                StockStatus = stockStatus,
                StockBadgeText = badgeText,
                SearchVector = searchVector,
                CreatedAt = createdAt,
                LastSyncedAt = DateTime.UtcNow
            };

            writeList.Add(writeProduct);
            readList.Add(readProduct);
        }

        const int batchSize = 500;
        for (int i = 0; i < writeList.Count; i += batchSize)
        {
            var writeBatch = writeList.Skip(i).Take(batchSize);
            var readBatch = readList.Skip(i).Take(batchSize);

            await _writeContext.Products.AddRangeAsync(writeBatch, cancellationToken);
            await _readContext.Products.AddRangeAsync(readBatch, cancellationToken);

            await _writeContext.SaveChangesAsync(cancellationToken);
            await _readContext.SaveChangesAsync(cancellationToken);
        }

        sw.Stop();

        var totalWrite = await _writeContext.Products.CountAsync(cancellationToken);
        var totalRead = await _readContext.Products.CountAsync(cancellationToken);

        _activityLog.Log(
            category: "SeedBulk",
            stage: "BulkSeeded",
            title: "[Bulk Fake Data Generated]",
            detail: $"Đã nạp thành công {request.Count:N0} sản phẩm vào Write DB & Read DB trong {sw.ElapsedMilliseconds}ms! Tổng DB hiện có: {totalWrite:N0} bản ghi.",
            status: "Success"
        );

        await _publisher.Publish(new BulkProductsSeededNotification(request.Count, "BulkInsert"), cancellationToken);

        return new SeedBulkResult
        {
            GeneratedCount = request.Count,
            ElapsedMilliseconds = sw.ElapsedMilliseconds,
            TotalWriteDbRecords = totalWrite,
            TotalReadDbRecords = totalRead,
            Message = $"Đã tạo và đồng bộ thành công {request.Count:N0} sản phẩm trong {sw.ElapsedMilliseconds}ms."
        };
    }
}
