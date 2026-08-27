using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Queries.GetProducts;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.GetProductById;

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLog;

    public GetProductByIdQueryHandler(AppDbContext context, IActivityLogService activityLog)
    {
        _context = context;
        _activityLog = activityLog;
    }

    public async Task<ProductDto?> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Sku = p.Sku,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (product == null)
        {
            _activityLog.Log(
                category: "Query",
                stage: "NotFound",
                title: "[GetProductById Not Found]",
                detail: $"Không tìm thấy sản phẩm với Id: {request.Id}",
                status: "Warning"
            );
            return null;
        }

        _activityLog.Log(
            category: "Query",
            stage: "QueryExecuted",
            title: "[GetProductById Executed]",
            detail: $"Đã lấy thông tin chi tiết của sản phẩm '{product.Name}' (SKU: {product.Sku}).",
            status: "Success"
        );

        return product;
    }
}
