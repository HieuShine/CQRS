using CQRS_Demo.Common.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Events.Handlers;

/// <summary>
/// Handler 1: Lắng nghe sự kiện ProductCreatedNotification để ghi nhận Audit Log vào hệ thống.
/// Chạy độc lập và không ảnh hưởng đến các Handler khác.
/// </summary>
public class AuditLogHandler : INotificationHandler<ProductCreatedNotification>
{
    private readonly ILogger<AuditLogHandler> _logger;
    private readonly IActivityLogService _activityLog;

    public AuditLogHandler(ILogger<AuditLogHandler> logger, IActivityLogService activityLog)
    {
        _logger = logger;
        _activityLog = activityLog;
    }

    public Task Handle(ProductCreatedNotification notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[AUDIT LOG] Sản phẩm mới đã được tạo: Id={ProductId}, Tên='{Name}', SKU={Sku}, Giá={Price:N0} đ",
            notification.ProductId, notification.Name, notification.Sku, notification.Price);

        _activityLog.Log(
            category: "DomainEvent",
            stage: "AuditLogged",
            title: "[AuditLogHandler Triggered]",
            detail: $"Đã ghi nhật ký kiểm toán cho sản phẩm '{notification.Name}' (SKU: {notification.Sku}).",
            status: "Success"
        );

        return Task.CompletedTask;
    }
}
