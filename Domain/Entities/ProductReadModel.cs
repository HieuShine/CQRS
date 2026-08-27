namespace CQRS_Demo.Domain.Entities;

/// <summary>
/// Read Model (Projection) phi chuẩn hóa lưu trong Read Database (read_cqrs.db).
/// Được tối ưu hóa chuyên biệt cho Query Side:
/// - Pre-computed FormattedPrice, StockStatus, StockBadgeText
/// - SearchVector tổng hợp đánh index tìm kiếm siêu tốc
/// </summary>
public class ProductReadModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Category { get; set; } = "Điện tử & Phụ kiện";
    public decimal Price { get; set; }
    public string FormattedPrice { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public string StockStatus { get; set; } = "InStock";
    public string StockBadgeText { get; set; } = "Còn hàng";
    public string SearchVector { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
}
