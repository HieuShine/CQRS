using MediatR;

namespace CQRS_Demo.Features.Products.Queries.GetProducts;

/// <summary>
/// Query lấy danh sách sản phẩm hỗ trợ tìm kiếm theo từ khóa (Tên hoặc SKU) và phân trang
/// </summary>
public record GetProductsQuery(
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<PagedResult<ProductDto>>;
