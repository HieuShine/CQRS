namespace CQRS_Demo.Domain.Entities;

/// <summary>
/// Domain Entity (Write Model) chuẩn hóa lưu trong Write Database (write_cqrs.db).
/// Phục vụ cho Command side (Create, Update, Delete) với đầy đủ quy tắc ràng buộc nghiệp vụ.
/// </summary>
public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Category { get; set; } = "Điện tử & Phụ kiện";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public int Version { get; set; } = 1;
}
