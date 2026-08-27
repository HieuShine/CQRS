using MediatR;

namespace CQRS_Demo.Features.Products.Events;

public record BulkProductsSeededNotification(
    int TotalRecords,
    string Mode
) : INotification;
