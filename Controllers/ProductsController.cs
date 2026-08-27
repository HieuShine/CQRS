using CQRS_Demo.Features.Products.Commands.CreateProduct;
using CQRS_Demo.Features.Products.Commands.DeleteProduct;
using CQRS_Demo.Features.Products.Commands.SeedBulk;
using CQRS_Demo.Features.Products.Commands.UpdateProduct;
using CQRS_Demo.Features.Products.Queries.Benchmark;
using CQRS_Demo.Features.Products.Queries.GetProductById;
using CQRS_Demo.Features.Products.Queries.GetProducts;
using CQRS_Demo.Features.Products.Queries.GetProductsKeyset;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CQRS_Demo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ISender _sender;

    public ProductsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// [QUERY - OFFSET PAGINATION] Phân trang truyền thống qua Skip/Take
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetProducts([FromQuery] GetProductsQuery query)
    {
        var result = await _sender.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// [QUERY - KEYSET PAGINATION ⭐] Phân trang hiện đại qua Cursor / Index Seek O(1)
    /// </summary>
    [HttpGet("keyset")]
    public async Task<ActionResult<KeysetResult<ProductDto>>> GetProductsKeyset([FromQuery] GetProductsKeysetQuery query)
    {
        var result = await _sender.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// [QUERY - READ DB] Lấy thông tin chi tiết 1 sản phẩm theo Id
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetProductById(Guid id)
    {
        var result = await _sender.Send(new GetProductByIdQuery(id));
        if (result == null)
        {
            return NotFound(new { message = $"Không tìm thấy sản phẩm với Id: {id}" });
        }
        return Ok(result);
    }

    /// <summary>
    /// [COMMAND - WRITE DB] Tạo mới sản phẩm
    /// </summary>
    [HttpPost]
    public async Task<ActionResult> CreateProduct([FromBody] CreateProductCommand command)
    {
        var newId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetProductById), new { id = newId }, new { id = newId, message = "Tạo sản phẩm thành công!" });
    }

    /// <summary>
    /// [COMMAND - WRITE DB] Cập nhật thông tin sản phẩm
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductCommand command)
    {
        if (id != command.Id)
        {
            return BadRequest(new { message = "Id trên URL và Body không khớp nhau." });
        }

        await _sender.Send(command);
        return Ok(new { message = "Cập nhật sản phẩm thành công!" });
    }

    /// <summary>
    /// [COMMAND - WRITE DB] Xóa sản phẩm
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteProduct(Guid id)
    {
        await _sender.Send(new DeleteProductCommand(id));
        return Ok(new { message = "Đã xóa sản phẩm thành công!" });
    }

    /// <summary>
    /// [COMMAND - BULK WRITE] Nạp số lượng lớn bản ghi ngẫu nhiên
    /// </summary>
    [HttpPost("seed-bulk")]
    public async Task<ActionResult<SeedBulkResult>> SeedBulk([FromBody] SeedBulkProductsCommand command)
    {
        var result = await _sender.Send(command);
        return Ok(result);
    }

    /// <summary>
    /// [QUERY - BENCHMARK] Chạy bài kiểm tra so sánh tốc độ Query giữa Read DB vs Write DB
    /// </summary>
    [HttpPost("benchmark")]
    public async Task<ActionResult<BenchmarkResult>> Benchmark([FromBody] RunBenchmarkQuery query)
    {
        var result = await _sender.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// [QUERY - BENCHMARK] So sánh tốc độ Phân trang: Offset (Skip) vs Keyset (Seek Index)
    /// </summary>
    [HttpPost("benchmark-pagination")]
    public async Task<ActionResult<PaginationBenchmarkResult>> BenchmarkPagination([FromBody] PaginationBenchmarkQuery query)
    {
        var result = await _sender.Send(query);
        return Ok(result);
    }
}
