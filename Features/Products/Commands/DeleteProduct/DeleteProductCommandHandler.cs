using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Events;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Commands.DeleteProduct;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, bool>
{
    private readonly WriteDbContext _writeContext;
    private readonly IPublisher _publisher;
    private readonly IActivityLogService _activityLog;
    private readonly ISyncSettingsService _syncSettings;
    private readonly ILogger<DeleteProductCommandHandler> _logger;

    public DeleteProductCommandHandler(
        WriteDbContext writeContext,
        IPublisher publisher,
        IActivityLogService activityLog,
        ISyncSettingsService syncSettings,
        ILogger<DeleteProductCommandHandler> logger)
    {
        _writeContext = writeContext;
        _publisher = publisher;
        _activityLog = activityLog;
        _syncSettings = syncSettings;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        _syncSettings.IncrementCommands();

        var product = await _writeContext.Products.FindAsync(new object[] { request.Id }, cancellationToken);
        if (product == null)
        {
            throw new KeyNotFoundException($"Không tìm thấy sản phẩm có Id: {request.Id} trong Write Database.");
        }

        var productName = product.Name;
        var productSku = product.Sku;

        _writeContext.Products.Remove(product);
        await _writeContext.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "Command",
            stage: "DatabaseSaved",
            title: "[Write DB Deleted]",
            detail: $"[GHI 1 DB] Đã xóa sản phẩm '{productName}' (SKU: {productSku}) khỏi write_cqrs.db.",
            status: "Success"
        );

        await _publisher.Publish(new ProductDeletedNotification(
            request.Id,
            productName,
            productSku
        ), cancellationToken);

        return true;
    }
}
