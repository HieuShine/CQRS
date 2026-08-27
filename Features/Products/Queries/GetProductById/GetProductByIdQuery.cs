using CQRS_Demo.Features.Products.Queries.GetProducts;
using MediatR;

namespace CQRS_Demo.Features.Products.Queries.GetProductById;

public record GetProductByIdQuery(Guid Id) : IRequest<ProductDto?>;
