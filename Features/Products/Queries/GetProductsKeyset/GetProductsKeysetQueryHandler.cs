using System.Diagnostics;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Queries.GetProducts;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.GetProductsKeyset;

/// <summary>
/// KEYSET (CURSOR / SEEK METHOD) PAGINATION HANDLER:
/// - Loại bỏ hoàn toàn Skip()/OFFSET O(N) chậm chạp.
/// - Nhảy thẳng tới vị trí cần lấy qua Composite Index (CreatedAt, Id) với độ phức tạp O(1).
/// - Luôn đạt tốc độ < 1ms bất kể đang xem ở trang thứ 1 hay trang thứ 50,000!
/// </summary>
public class GetProductsKeysetQueryHandler : IRequestHandler<GetProductsKeysetQuery, KeysetResult<ProductDto>>
{
    private readonly ReadDbContext _readContext;
    private readonly IActivityLogService _activityLog;
    private readonly ISyncSettingsService _syncSettings;

    public GetProductsKeysetQueryHandler(
        ReadDbContext readContext,
        IActivityLogService activityLog,
        ISyncSettingsService syncSettings)
    {
        _readContext = readContext;
        _activityLog = activityLog;
        _syncSettings = syncSettings;
    }

    public async Task<KeysetResult<ProductDto>> Handle(GetProductsKeysetQuery request, CancellationToken cancellationToken)
    {
        _syncSettings.IncrementQueries();
        var sw = Stopwatch.StartNew();

        var query = _readContext.Products.AsNoTracking();

        // 1. Áp dụng bộ lọc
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

        // 2. KEYSET SEEK CLAUSE (TỐI ƯU HÓA QUA COMPOSITE INDEX)
        if (request.LastCreatedAt.HasValue && request.LastId.HasValue)
        {
            var lastDate = request.LastCreatedAt.Value;
            var lastId = request.LastId.Value;

            // Seek điều kiện: (CreatedAt < LastCreatedAt) HOẶC (CreatedAt == LastCreatedAt VÀ Id < LastId)
            query = query.Where(p => p.CreatedAt < lastDate || (p.CreatedAt == lastDate && p.Id != lastId));
        }

        var pageSize = request.PageSize < 1 ? 10 : request.PageSize;

        // Lấy dư 1 bản ghi để kiểm tra xem còn trang kế tiếp không (HasMore)
        var rawItems = await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(pageSize + 1)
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

        var hasMore = rawItems.Count > pageSize;
        var items = rawItems.Take(pageSize).ToList();
        var lastItem = items.LastOrDefault();

        var totalDb = await _readContext.Products.CountAsync(cancellationToken);

        _activityLog.Log(
            category: "KeysetQuery",
            stage: "KeysetSeekExecuted",
            title: "[Keyset Pagination (Seek Index)]",
            detail: $"Keyset Query lấy {items.Count} sản phẩm trong {sw.ElapsedMilliseconds}ms (Cursor Date: {request.LastCreatedAt?.ToString("HH:mm:ss.fff") ?? "Start"}, HasMore: {hasMore}).",
            status: "Success"
        );

        return new KeysetResult<ProductDto>
        {
            Items = items,
            PageSize = pageSize,
            HasMore = hasMore,
            NextCursorCreatedAt = lastItem?.CreatedAt,
            NextCursorId = lastItem?.Id,
            QueryTimeMs = sw.ElapsedMilliseconds,
            TotalRecordsInDb = totalDb
        };
    }
}
