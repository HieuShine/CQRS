using System.Diagnostics;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.GetProducts;

public class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, PagedResult<ProductDto>>
{
    private readonly ReadDbContext _readContext;
    private readonly IActivityLogService _activityLog;
    private readonly ISyncSettingsService _syncSettings;

    public GetProductsQueryHandler(
        ReadDbContext readContext,
        IActivityLogService activityLog,
        ISyncSettingsService syncSettings)
    {
        _readContext = readContext;
        _activityLog = activityLog;
        _syncSettings = syncSettings;
    }

    public async Task<PagedResult<ProductDto>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        _syncSettings.IncrementQueries();
        var sw = Stopwatch.StartNew();

        var query = _readContext.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLowerInvariant();
            query = query.Where(p => p.SearchVector.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(request.Category) && request.Category != "Tất cả")
        {
            query = query.Where(p => p.Category == request.Category);
        }

        if (!string.IsNullOrWhiteSpace(request.StockStatus) && request.StockStatus != "All")
        {
            query = query.Where(p => p.StockStatus == request.StockStatus);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        var pageSize = request.PageSize < 1 ? 10 : request.PageSize;

        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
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
            .ToListAsync(cancellationToken);

        sw.Stop();

        _activityLog.Log(
            category: "Query",
            stage: "QueryExecuted",
            title: "[ĐỌC 1 DB (Read DB)]",
            detail: $"Query lấy {items.Count}/{totalCount} sản phẩm từ read_cqrs.db trong {sw.ElapsedMilliseconds}ms (Trang {pageNumber}, Search: '{request.SearchTerm ?? "Tất cả"}').",
            status: "Success"
        );

        return new PagedResult<ProductDto>(items, totalCount, pageNumber, pageSize, sw.ElapsedMilliseconds);
    }
}
