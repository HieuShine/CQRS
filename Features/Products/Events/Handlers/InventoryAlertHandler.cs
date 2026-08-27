using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Events.Handlers;

public class InventoryAlertHandler : INotificationHandler<ProductCreatedNotification>
{
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<InventoryAlertHandler> _logger;

    public InventoryAlertHandler(IActivityLogService activityLog, ILogger<InventoryAlertHandler> logger)
    {
        _activityLog = activityLog;
        _logger = logger;
    }

    public Task Handle(ProductCreatedNotification notification, CancellationToken cancellationToken)
    {
        if (notification.StockQuantity <= 5)
        {
            _logger.LogWarning("[Inventory Alert] Sản phẩm '{Name}' (SKU: {Sku}) có số lượng tồn kho thấp: {Qty}",
                notification.Name, notification.Sku, notification.StockQuantity);

            _activityLog.Log(
                category: "DomainEvent",
                stage: "LowStockWarning",
                title: "[Low Stock Alert!]",
                detail: $"CẢNH BÁO TỒN KHO: Sản phẩm '{notification.Name}' chỉ còn {notification.StockQuantity} cái! Đã kích hoạt thông báo nhập hàng.",
                status: "Warning"
            );
        }

        return Task.CompletedTask;
    }
}
