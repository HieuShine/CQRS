using CQRS_Demo.Common.Exceptions;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Events;
using CQRS_Demo.Infrastructure.Persistence;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, bool>
{
    private readonly WriteDbContext _writeContext;
    private readonly IPublisher _publisher;
    private readonly IActivityLogService _activityLog;
    private readonly ISyncSettingsService _syncSettings;
    private readonly ILogger<UpdateProductCommandHandler> _logger;

    public UpdateProductCommandHandler(
        WriteDbContext writeContext,
        IPublisher publisher,
        IActivityLogService activityLog,
        ISyncSettingsService syncSettings,
        ILogger<UpdateProductCommandHandler> logger)
    {
        _writeContext = writeContext;
        _publisher = publisher;
        _activityLog = activityLog;
        _syncSettings = syncSettings;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        _syncSettings.IncrementCommands();

        var product = await _writeContext.Products.FindAsync(new object[] { request.Id }, cancellationToken);
        if (product == null)
        {
            throw new KeyNotFoundException($"Không tìm thấy sản phẩm với Id: {request.Id} trong Write Database.");
        }

        var skuNormalized = request.Sku.Trim().ToUpperInvariant();
        var skuDuplicate = await _writeContext.Products
            .AnyAsync(p => p.Sku == skuNormalized && p.Id != request.Id, cancellationToken);

        if (skuDuplicate)
        {
            throw new CustomValidationException(new[]
            {
                new ValidationFailure(nameof(request.Sku), $"Mã SKU '{request.Sku}' đã thuộc về một sản phẩm khác.")
            });
        }

        product.Name = request.Name.Trim();
        product.Sku = skuNormalized;
        product.Category = string.IsNullOrWhiteSpace(request.Category) ? product.Category : request.Category.Trim();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.Description = request.Description ?? "";
        product.UpdatedAt = DateTime.UtcNow;
        product.Version++;

        await _writeContext.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "Command",
            stage: "DatabaseSaved",
            title: "[Write DB Updated]",
            detail: $"[GHI 1 DB] Đã cập nhật sản phẩm '{product.Name}' trên write_cqrs.db.",
            status: "Success"
        );

        await _publisher.Publish(new ProductUpdatedNotification(
            product.Id,
            product.Name,
            product.Sku,
            product.Category,
            product.Price,
            product.StockQuantity,
            product.Description,
            product.UpdatedAt
        ), cancellationToken);

        return true;
    }
}
