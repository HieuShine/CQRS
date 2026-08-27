using MediatR;

namespace CQRS_Demo.Features.Products.Events;

/// <summary>
/// Domain Event (Notification) được phát đi khi một sản phẩm mới được tạo thành công trong hệ thống.
/// Sử dụng MediatR INotification theo mô hình Pub/Sub (Publish - Subscribe).
/// </summary>
public record ProductCreatedNotification(
    Guid ProductId,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity
) : INotification;
