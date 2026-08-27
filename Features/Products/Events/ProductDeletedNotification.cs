using MediatR;

namespace CQRS_Demo.Features.Products.Events;

public record ProductDeletedNotification(
    Guid Id,
    string Name,
    string Sku
) : INotification;
