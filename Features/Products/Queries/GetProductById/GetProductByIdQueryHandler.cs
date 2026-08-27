using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Queries.GetProducts;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.GetProductById;

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly ReadDbContext _readContext;
    private readonly IActivityLogService _activityLog;
    private readonly ISyncSettingsService _syncSettings;

    public GetProductByIdQueryHandler(
        ReadDbContext readContext,
        IActivityLogService activityLog,
        ISyncSettingsService syncSettings)
    {
        _readContext = readContext;
        _activityLog = activityLog;
        _syncSettings = syncSettings;
    }

    public async Task<ProductDto?> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        _syncSettings.IncrementQueries();

        var item = await _readContext.Products
            .AsNoTracking()
            .Where(p => p.Id == request.Id)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Sku = p.Sku,
                Category = p.Category,
                Price = p.Price,
                FormattedPrice = p.FormattedPrice,
                StockQuantity = p.StockQuantity,
                StockStatus = p.StockStatus,
                StockBadgeText = p.StockBadgeText,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt,
                LastSyncedAt = p.LastSyncedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (item != null)
        {
            _activityLog.Log(
                category: "Query",
                stage: "QueryExecuted",
                title: "[ĐỌC 1 DB (GetById)]",
                detail: $"Đọc chi tiết sản phẩm '{item.Name}' từ read_cqrs.db.",
                status: "Success"
            );
        }

        return item;
    }
}
