using System.Globalization;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Domain.Entities;
using CQRS_Demo.Features.Products.Events;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Events.Handlers;

/// <summary>
/// READ DB PROJECTION HANDLER (Trái tim của kiến trúc CQRS 2 Database)
/// Lắng nghe Domain Events từ Write Side và replicate sang Read Database (read_cqrs.db).
/// </summary>
public class ReadDbProjectionHandler :
    INotificationHandler<ProductCreatedNotification>,
    INotificationHandler<ProductUpdatedNotification>,
    INotificationHandler<ProductDeletedNotification>,
    INotificationHandler<BulkProductsSeededNotification>
{
    private readonly ReadDbContext _readContext;
    private readonly ISyncSettingsService _syncSettings;
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<ReadDbProjectionHandler> _logger;
    private static readonly CultureInfo VnCulture = new("vi-VN");

    public ReadDbProjectionHandler(
        ReadDbContext readContext,
        ISyncSettingsService syncSettings,
        IActivityLogService activityLog,
        ILogger<ReadDbProjectionHandler> logger)
    {
        _readContext = readContext;
        _syncSettings = syncSettings;
        _activityLog = activityLog;
        _logger = logger;
    }

    public async Task Handle(ProductCreatedNotification notification, CancellationToken cancellationToken)
    {
        if (_syncSettings.SyncMode == "Eventual" && _syncSettings.EventualDelayMs > 0)
        {
            _activityLog.Log(
                category: "EventualConsistency",
                stage: "SyncDelayed",
                title: "[Eventual Consistency Delay]",
                detail: $"Đang giữ message trong Queue (Trễ {_syncSettings.EventualDelayMs}ms trước khi đẩy vào Read DB)...",
                status: "Warning"
            );
            await Task.Delay(_syncSettings.EventualDelayMs, cancellationToken);
        }

        var stockStatus = notification.StockQuantity <= 0 ? "OutOfStock" : (notification.StockQuantity <= 5 ? "LowStock" : "InStock");
        var badgeText = notification.StockQuantity <= 0 ? "Hết hàng" : (notification.StockQuantity <= 5 ? $"Sắp hết ({notification.StockQuantity})" : $"Còn hàng ({notification.StockQuantity})");
        var formattedPrice = notification.Price.ToString("N0", VnCulture) + " đ";
        var searchVector = $"{notification.Name} {notification.Sku} {notification.Category}".ToLowerInvariant();

        var readModel = new ProductReadModel
        {
            Id = notification.Id,
            Name = notification.Name,
            Sku = notification.Sku,
            Category = notification.Category,
            Price = notification.Price,
            FormattedPrice = formattedPrice,
            StockQuantity = notification.StockQuantity,
            StockStatus = stockStatus,
            StockBadgeText = badgeText,
            SearchVector = searchVector,
            CreatedAt = notification.CreatedAt,
            LastSyncedAt = DateTime.UtcNow
        };

        _readContext.Products.Add(readModel);
        await _readContext.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "ReadProjection",
            stage: "ReadDbSynced",
            title: "[Read DB Projected & Indexed]",
            detail: $"Đã đồng bộ sản phẩm '{readModel.Name}' sang read_cqrs.db (Flat Model, Pre-computed: {formattedPrice}, {badgeText}).",
            status: "Success"
        );

        _logger.LogInformation("[CQRS Read Projection] Đã replicate Id={Id} sang Read DB", readModel.Id);
    }

    public async Task Handle(ProductUpdatedNotification notification, CancellationToken cancellationToken)
    {
        if (_syncSettings.SyncMode == "Eventual" && _syncSettings.EventualDelayMs > 0)
        {
            await Task.Delay(_syncSettings.EventualDelayMs, cancellationToken);
        }

        var existing = await _readContext.Products.FindAsync(new object[] { notification.Id }, cancellationToken);
        if (existing != null)
        {
            existing.Name = notification.Name;
            existing.Sku = notification.Sku;
            existing.Category = notification.Category;
            existing.Price = notification.Price;
            existing.FormattedPrice = notification.Price.ToString("N0", VnCulture) + " đ";
            existing.StockQuantity = notification.StockQuantity;
            existing.StockStatus = notification.StockQuantity <= 0 ? "OutOfStock" : (notification.StockQuantity <= 5 ? "LowStock" : "InStock");
            existing.StockBadgeText = notification.StockQuantity <= 0 ? "Hết hàng" : (notification.StockQuantity <= 5 ? $"Sắp hết ({notification.StockQuantity})" : $"Còn hàng ({notification.StockQuantity})");
            existing.SearchVector = $"{notification.Name} {notification.Sku} {notification.Category}".ToLowerInvariant();
            existing.UpdatedAt = notification.UpdatedAt;
            existing.LastSyncedAt = DateTime.UtcNow;

            await _readContext.SaveChangesAsync(cancellationToken);

            _activityLog.Log(
                category: "ReadProjection",
                stage: "ReadDbSynced",
                title: "[Read DB Updated]",
                detail: $"Đã cập nhật bản ghi '{existing.Name}' trong read_cqrs.db.",
                status: "Success"
            );
        }
    }

    public async Task Handle(ProductDeletedNotification notification, CancellationToken cancellationToken)
    {
        if (_syncSettings.SyncMode == "Eventual" && _syncSettings.EventualDelayMs > 0)
        {
            await Task.Delay(_syncSettings.EventualDelayMs, cancellationToken);
        }

        var existing = await _readContext.Products.FindAsync(new object[] { notification.Id }, cancellationToken);
        if (existing != null)
        {
            _readContext.Products.Remove(existing);
            await _readContext.SaveChangesAsync(cancellationToken);

            _activityLog.Log(
                category: "ReadProjection",
                stage: "ReadDbSynced",
                title: "[Read DB Removed]",
                detail: $"Đã xóa bản ghi '{notification.Name}' khỏi read_cqrs.db.",
                status: "Success"
            );
        }
    }

    public async Task Handle(BulkProductsSeededNotification notification, CancellationToken cancellationToken)
    {
        _activityLog.Log(
            category: "ReadProjection",
            stage: "BulkSynced",
            title: "[Bulk Sync Complete]",
            detail: $"Đã hoàn tất đồng bộ hàng loạt {notification.TotalRecords:N0} bản ghi giữa Write DB và Read DB.",
            status: "Success"
        );
        await Task.CompletedTask;
    }
}
