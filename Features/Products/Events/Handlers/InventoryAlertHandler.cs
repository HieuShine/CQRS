using CQRS_Demo.Common.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Events.Handlers;

/// <summary>
/// Handler 2: Lắng nghe sự kiện ProductCreatedNotification để kiểm tra lượng tồn kho khởi tạo
/// và phát đi cảnh báo tới bộ phận kho vận nếu số lượng tồn quá thấp.
/// </summary>
public class InventoryAlertHandler : INotificationHandler<ProductCreatedNotification>
{
    private readonly ILogger<InventoryAlertHandler> _logger;
    private readonly IActivityLogService _activityLog;

    public InventoryAlertHandler(ILogger<InventoryAlertHandler> logger, IActivityLogService activityLog)
    {
        _logger = logger;
        _activityLog = activityLog;
    }

    public Task Handle(ProductCreatedNotification notification, CancellationToken cancellationToken)
    {
        var isLowStock = notification.StockQuantity <= 5;
        
        if (isLowStock)
        {
            _logger.LogWarning(
                "[INVENTORY ALERT] Cảnh báo tồn kho thấp cho sản phẩm '{Name}' (SKU: {Sku}): Chỉ còn {Stock} đơn vị!",
                notification.Name, notification.Sku, notification.StockQuantity);

            _activityLog.Log(
                category: "DomainEvent",
                stage: "InventoryAlert",
                title: "[InventoryAlertHandler Triggered] Cảnh báo tồn kho thấp!",
                detail: $"Sản phẩm '{notification.Name}' được tạo với số lượng tồn kho thấp ({notification.StockQuantity} đơn vị). Đã gửi cảnh báo đến quản lý kho.",
                status: "Warning"
            );
        }
        else
        {
            _logger.LogInformation(
                "[INVENTORY] Đã cập nhật định mức kho cho sản phẩm '{Name}': {Stock} đơn vị.",
                notification.Name, notification.StockQuantity);

            _activityLog.Log(
                category: "DomainEvent",
                stage: "InventoryUpdated",
                title: "[InventoryAlertHandler Triggered] Định mức kho an toàn",
                detail: $"Đã kiểm tra số lượng tồn kho ({notification.StockQuantity} đơn vị). Mức tồn đạt yêu cầu an toàn.",
                status: "Success"
            );
        }

        return Task.CompletedTask;
    }
}
