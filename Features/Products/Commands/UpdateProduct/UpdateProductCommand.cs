using MediatR;

namespace CQRS_Demo.Features.Products.Commands.UpdateProduct;

/// <summary>
/// Command cập nhật thông tin sản phẩm (Tên, SKU, Giá, Số lượng tồn kho)
/// </summary>
public record UpdateProductCommand(
    Guid Id,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity
) : IRequest<bool>;
