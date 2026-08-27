using CQRS_Demo.Common.Exceptions;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Domain.Entities;
using CQRS_Demo.Features.Products.Events;
using CQRS_Demo.Infrastructure.Persistence;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Commands.CreateProduct;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Guid>
{
    private readonly WriteDbContext _writeContext;
    private readonly IPublisher _publisher;
    private readonly IActivityLogService _activityLog;
    private readonly ISyncSettingsService _syncSettings;
    private readonly ILogger<CreateProductCommandHandler> _logger;

    public CreateProductCommandHandler(
        WriteDbContext writeContext,
        IPublisher publisher,
        IActivityLogService activityLog,
        ISyncSettingsService syncSettings,
        ILogger<CreateProductCommandHandler> logger)
    {
        _writeContext = writeContext;
        _publisher = publisher;
        _activityLog = activityLog;
        _syncSettings = syncSettings;
        _logger = logger;
    }

    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        _syncSettings.IncrementCommands();

        var skuNormalized = request.Sku.Trim().ToUpperInvariant();
        var skuExists = await _writeContext.Products
            .AnyAsync(p => p.Sku == skuNormalized, cancellationToken);

        if (skuExists)
        {
            _activityLog.Log(
                category: "Command",
                stage: "ValidationFailed",
                title: "[Write DB Rule Check Failed]",
                detail: $"Mã SKU '{request.Sku}' đã tồn tại trong Write Database (write_cqrs.db).",
                status: "Error"
            );

            throw new CustomValidationException(new[]
            {
                new ValidationFailure(nameof(request.Sku), $"Mã SKU '{request.Sku}' đã tồn tại. Vui lòng chọn mã khác.")
            });
        }

        var category = string.IsNullOrWhiteSpace(request.Category) ? "Điện tử & Phụ kiện" : request.Category.Trim();
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Sku = skuNormalized,
            Category = category,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            Description = request.Description ?? "",
            CreatedAt = DateTime.UtcNow,
            Version = 1
        };

        _writeContext.Products.Add(product);
        await _writeContext.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "Command",
            stage: "DatabaseSaved",
            title: "[Write DB Saved]",
            detail: $"[GHI 1 DB] Đã lưu bản ghi '{product.Name}' (SKU: {product.Sku}) vào write_cqrs.db.",
            status: "Success"
        );

        _logger.LogInformation("[CQRS Command] Đã ghi Write DB: Id={Id}, Sku={Sku}", product.Id, product.Sku);

        _activityLog.Log(
            category: "DomainEvent",
            stage: "EventDispatched",
            title: "[Domain Event Dispatched]",
            detail: $"Phát tán ProductCreatedNotification để kích hoạt ReadDbProjectionHandler đồng bộ sang read_cqrs.db...",
            status: "Info"
        );

        await _publisher.Publish(new ProductCreatedNotification(
            product.Id,
            product.Name,
            product.Sku,
            product.Category,
            product.Price,
            product.StockQuantity,
            product.Description,
            product.CreatedAt
        ), cancellationToken);

        return product.Id;
    }
}
