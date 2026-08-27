using MediatR;

namespace CQRS_Demo.Features.Products.Commands.UpdateProduct;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    string Sku,
    string Category,
    decimal Price,
    int StockQuantity,
    string Description = ""
) : IRequest<bool>;
