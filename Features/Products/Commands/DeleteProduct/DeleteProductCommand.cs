using MediatR;

namespace CQRS_Demo.Features.Products.Commands.DeleteProduct;

/// <summary>
/// Command xóa sản phẩm theo Id
/// </summary>
public record DeleteProductCommand(Guid Id) : IRequest<bool>;
