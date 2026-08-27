using MediatR;

namespace CQRS_Demo.Features.Products.Commands.CreateProduct;

/// <summary>
/// Command yêu cầu tạo một sản phẩm mới trong hệ thống.
/// Trả về Guid (Id của sản phẩm vừa tạo).
/// </summary>
public record CreateProductCommand(
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity
) : IRequest<Guid>;
