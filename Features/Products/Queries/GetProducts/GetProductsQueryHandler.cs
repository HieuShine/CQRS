using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.GetProducts;

/// <summary>
/// Handler xử lý Query lấy danh sách sản phẩm:
/// - Áp dụng AsNoTracking() để tối ưu hiệu năng đọc (Read-Only)
/// - Hỗ trợ lọc theo SearchTerm (Tên hoặc Sku)
/// - Phân trang linh hoạt (Pagination)
/// </summary>
public class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, PagedResult<ProductDto>>
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLog;

    public GetProductsQueryHandler(AppDbContext context, IActivityLogService activityLog)
    {
        _context = context;
        _activityLog = activityLog;
    }

    public async Task<PagedResult<ProductDto>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        // 1. Khởi tạo truy vấn AsNoTracking() để không theo dõi state, tăng tốc độ truy vấn
        var query = _context.Products.AsNoTracking();

        // 2. Lọc theo từ khóa tìm kiếm (nếu có)
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Sku.ToLower().Contains(term));
        }

        // 3. Đếm tổng số lượng bản ghi khớp
        var totalCount = await query.CountAsync(cancellationToken);

        // 4. Phân trang và sắp xếp theo ngày tạo mới nhất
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
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        _activityLog.Log(
            category: "Query",
            stage: "QueryExecuted",
            title: "[Query AsNoTracking() Executed]",
            detail: $"Truy vấn GetProductsQuery thành công: Lấy được {items.Count}/{totalCount} sản phẩm (Trang {pageNumber}, Từ khóa: '{request.SearchTerm ?? "Tất cả"}').",
            status: "Success"
        );

        return new PagedResult<ProductDto>(items, totalCount, pageNumber, pageSize);
    }
}
