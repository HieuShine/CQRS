namespace CQRS_Demo.Domain.Entities;

/// <summary>
/// Domain Entity đại diện cho bảng Product trong CSDL SQLite
/// </summary>
public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>
    /// Tên sản phẩm (Bắt buộc, tối đa 200 ký tự)
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Mã SKU duy nhất (Bắt buộc, tối đa 50 ký tự, Unique)
    /// </summary>
    public string Sku { get; set; } = string.Empty;
    
    /// <summary>
    /// Giá bán (decimal)
    /// </summary>
    public decimal Price { get; set; }
    
    /// <summary>
    /// Số lượng tồn kho (int)
    /// </summary>
    public int StockQuantity { get; set; }
    
    /// <summary>
    /// Thời gian tạo bản ghi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Thời gian cập nhật gần nhất
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}
