using MediatR;

namespace CQRS_Demo.Features.Products.Commands.CreateProduct;

public record CreateProductCommand(
    string Name,
    string Sku,
    string Category,
    decimal Price,
    int StockQuantity,
    string Description = ""
) : IRequest<Guid>;
