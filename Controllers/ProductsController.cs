using CQRS_Demo.Features.Products.Commands.CreateProduct;
using CQRS_Demo.Features.Products.Commands.DeleteProduct;
using CQRS_Demo.Features.Products.Commands.UpdateProduct;
using CQRS_Demo.Features.Products.Queries.GetProductById;
using CQRS_Demo.Features.Products.Queries.GetProducts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CQRS_Demo.Controllers;

/// <summary>
/// Thin Controller: Controller mỏng, hoàn toàn không chứa business logic hay DbContext.
/// Chỉ inject duy nhất `ISender` để điều phối (dispatch) các Command và Query tới MediatR Pipeline.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly ISender _sender;

    public ProductsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// [QUERY] Lấy danh sách sản phẩm có tìm kiếm và phân trang
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProducts([FromQuery] GetProductsQuery query, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// [QUERY] Lấy chi tiết sản phẩm theo Id
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProductById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetProductByIdQuery(id), cancellationToken);
        if (result == null)
        {
            return NotFound(new { message = $"Không tìm thấy sản phẩm với Id: {id}" });
        }
        return Ok(result);
    }

    /// <summary>
    /// [COMMAND] Tạo mới sản phẩm (Tự động chạy ValidationBehavior, lưu DB và bắn Domain Event)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductCommand command, CancellationToken cancellationToken)
    {
        var productId = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { id = productId }, new { id = productId, message = "Tạo sản phẩm thành công!" });
    }

    /// <summary>
    /// [COMMAND] Cập nhật thông tin sản phẩm
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductCommand command, CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest(new { message = "Id trên URL không trùng khớp với Id trong Body." });
        }

        var success = await _sender.Send(command, cancellationToken);
        if (!success)
        {
            return NotFound(new { message = $"Không tìm thấy sản phẩm với Id: {id}" });
        }

        return Ok(new { message = "Cập nhật sản phẩm thành công!" });
    }

    /// <summary>
    /// [COMMAND] Xóa sản phẩm theo Id
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken)
    {
        var success = await _sender.Send(new DeleteProductCommand(id), cancellationToken);
        if (!success)
        {
            return NotFound(new { message = $"Không tìm thấy sản phẩm với Id: {id} để xóa." });
        }

        return Ok(new { message = "Đã xóa sản phẩm thành công!" });
    }
}
