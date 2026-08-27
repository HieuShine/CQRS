using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Events.Handlers;

public class AuditLogHandler : INotificationHandler<ProductCreatedNotification>
{
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<AuditLogHandler> _logger;

    public AuditLogHandler(IActivityLogService activityLog, ILogger<AuditLogHandler> logger)
    {
        _activityLog = activityLog;
        _logger = logger;
    }

    public Task Handle(ProductCreatedNotification notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation("[Audit Log] Ghi nhận tạo mới Product: Id={Id}, Sku={Sku}, Name={Name}",
            notification.Id, notification.Sku, notification.Name);

        _activityLog.Log(
            category: "DomainEvent",
            stage: "AuditLogCreated",
            title: "[Audit Log Recorded]",
            detail: $"Hệ thống kiểm toán đã ghi nhận bản ghi mới: SKU={notification.Sku}, Giá={notification.Price:N0} đ, Tồn kho={notification.StockQuantity}.",
            status: "Info"
        );

        return Task.CompletedTask;
    }
}
