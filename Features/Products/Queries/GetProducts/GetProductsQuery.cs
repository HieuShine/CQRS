using MediatR;

namespace CQRS_Demo.Features.Products.Queries.GetProducts;

public record GetProductsQuery(
    string? SearchTerm = null,
    string? Category = null,
    string? StockStatus = null,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<PagedResult<ProductDto>>;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / (PageSize > 0 ? PageSize : 10));
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
    public double QueryTimeMs { get; set; }

    public PagedResult() { }

    public PagedResult(List<T> items, int totalCount, int pageNumber, int pageSize, double queryTimeMs = 0)
    {
        Items = items;
        TotalCount = totalCount;
        PageNumber = pageNumber;
        PageSize = pageSize;
        QueryTimeMs = queryTimeMs;
    }
}
