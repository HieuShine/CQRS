using CQRS_Demo.Features.Products.Queries.GetProducts;
using MediatR;

namespace CQRS_Demo.Features.Products.Queries.GetProductById;

/// <summary>
/// Query lấy chi tiết một sản phẩm theo Id
/// </summary>
public record GetProductByIdQuery(Guid Id) : IRequest<ProductDto?>;
