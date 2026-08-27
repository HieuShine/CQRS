using MediatR;

namespace CQRS_Demo.Features.Products.Events;

public record ProductUpdatedNotification(
    Guid Id,
    string Name,
    string Sku,
    string Category,
    decimal Price,
    int StockQuantity,
    string Description,
    DateTime? UpdatedAt
) : INotification;
