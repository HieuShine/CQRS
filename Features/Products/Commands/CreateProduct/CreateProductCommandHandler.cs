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

/// <summary>
/// Handler xử lý Command tạo mới sản phẩm:
/// 1. Kiểm tra tính duy nhất của SKU trong CSDL SQLite
/// 2. Khởi tạo và lưu Entity vào SQLite DB
/// 3. Bắn Domain Event (Notification) qua IPublisher cho các Handlers xử lý bất đồng bộ
/// 4. Trả về Id của sản phẩm mới tạo
/// </summary>
public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Guid>
{
    private readonly AppDbContext _context;
    private readonly IPublisher _publisher;
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<CreateProductCommandHandler> _logger;

    public CreateProductCommandHandler(
        AppDbContext context,
        IPublisher publisher,
        IActivityLogService activityLog,
        ILogger<CreateProductCommandHandler> logger)
    {
        _context = context;
        _publisher = publisher;
        _activityLog = activityLog;
        _logger = logger;
    }

    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        // 1. Kiểm tra SKU đã tồn tại chưa
        var skuExists = await _context.Products
            .AnyAsync(p => p.Sku.ToLower() == request.Sku.Trim().ToLower(), cancellationToken);

        if (skuExists)
        {
            _activityLog.Log(
                category: "Command",
                stage: "ValidationFailed",
                title: "[Business Rule Check Failed]",
                detail: $"Mã SKU '{request.Sku}' đã tồn tại trong CSDL SQLite.",
                status: "Error"
            );

            throw new CustomValidationException(new[]
            {
                new ValidationFailure(nameof(request.Sku), $"Mã SKU '{request.Sku}' đã tồn tại trong hệ thống. Vui lòng chọn mã khác.")
            });
        }

        // 2. Tạo Entity mới
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Sku = request.Sku.Trim().ToUpperInvariant(),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CreatedAt = DateTime.UtcNow
        };

        // 3. Ghi xuống SQLite Database
        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "Command",
            stage: "DatabaseSaved",
            title: "[SQLite DB Saved]",
            detail: $"Đã chèn bản ghi Product '{product.Name}' vào file cqrs_practice.db với Id: {product.Id}.",
            status: "Success"
        );

        _logger.LogInformation("[CQRS Command] Đã tạo sản phẩm thành công: Id={Id}, Sku={Sku}", product.Id, product.Sku);

        // 4. Phát tán Domain Event (Pub/Sub Notification)
        _activityLog.Log(
            category: "DomainEvent",
            stage: "EventDispatched",
            title: "[Domain Event Dispatched]",
            detail: $"Phát tán sự kiện ProductCreatedNotification tới tất cả các Notification Handlers đã đăng ký.",
            status: "Info"
        );

        await _publisher.Publish(new ProductCreatedNotification(
            product.Id,
            product.Name,
            product.Sku,
            product.Price,
            product.StockQuantity
        ), cancellationToken);

        return product.Id;
    }
}
