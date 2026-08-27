using CQRS_Demo.Features.Products.Queries.GetProducts;
using MediatR;

namespace CQRS_Demo.Features.Products.Queries.GetProductsKeyset;

public record GetProductsKeysetQuery(
    string? SearchTerm = null,
    string? Category = null,
    string? StockStatus = null,
    int PageSize = 10,
    DateTime? LastCreatedAt = null,
    Guid? LastId = null
) : IRequest<KeysetResult<ProductDto>>;

public class KeysetResult<T>
{
    public List<T> Items { get; set; } = new();
    public int PageSize { get; set; }
    public bool HasMore { get; set; }
    public DateTime? NextCursorCreatedAt { get; set; }
    public Guid? NextCursorId { get; set; }
    public double QueryTimeMs { get; set; }
    public string PaginationType { get; set; } = "Keyset (Seek B-Tree Index)";
    public int TotalRecordsInDb { get; set; }
}
