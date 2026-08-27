using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Commands.DeleteProduct;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, bool>
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<DeleteProductCommandHandler> _logger;

    public DeleteProductCommandHandler(
        AppDbContext context,
        IActivityLogService activityLog,
        ILogger<DeleteProductCommandHandler> logger)
    {
        _context = context;
        _activityLog = activityLog;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

        if (product == null)
        {
            _activityLog.Log(
                category: "Command",
                stage: "NotFound",
                title: "[Delete Product Failed]",
                detail: $"Không tìm thấy sản phẩm cần xóa với Id: {request.Id}",
                status: "Warning"
            );
            return false;
        }

        var productName = product.Name;
        var productSku = product.Sku;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "Command",
            stage: "DatabaseDeleted",
            title: "[SQLite DB Deleted]",
            detail: $"Đã xóa vĩnh viễn sản phẩm '{productName}' (SKU: {productSku}) khỏi CSDL.",
            status: "Success"
        );

        _logger.LogInformation("[CQRS Command] Đã xóa sản phẩm: Id={Id}, Sku={Sku}", request.Id, productSku);
        return true;
    }
}
