using CQRS_Demo.Common.Exceptions;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, bool>
{
    private readonly AppDbContext _context;
    private readonly IActivityLogService _activityLog;
    private readonly ILogger<UpdateProductCommandHandler> _logger;

    public UpdateProductCommandHandler(
        AppDbContext context,
        IActivityLogService activityLog,
        ILogger<UpdateProductCommandHandler> logger)
    {
        _context = context;
        _activityLog = activityLog;
        _logger = logger;
    }

    public async Task<bool> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

        if (product == null)
        {
            _activityLog.Log(
                category: "Command",
                stage: "NotFound",
                title: "[Update Product Failed]",
                detail: $"Không tìm thấy sản phẩm với Id: {request.Id}",
                status: "Error"
            );
            return false;
        }

        // Kiểm tra SKU có bị trùng với sản phẩm khác không
        var duplicateSku = await _context.Products
            .AnyAsync(p => p.Id != request.Id && p.Sku.ToLower() == request.Sku.Trim().ToLower(), cancellationToken);

        if (duplicateSku)
        {
            _activityLog.Log(
                category: "Command",
                stage: "ValidationFailed",
                title: "[Update Failed - SKU Exists]",
                detail: $"Mã SKU '{request.Sku}' đã thuộc về một sản phẩm khác.",
                status: "Error"
            );

            throw new CustomValidationException(new[]
            {
                new ValidationFailure(nameof(request.Sku), $"Mã SKU '{request.Sku}' đã thuộc về một sản phẩm khác trong hệ thống.")
            });
        }

        product.Name = request.Name.Trim();
        product.Sku = request.Sku.Trim().ToUpperInvariant();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _activityLog.Log(
            category: "Command",
            stage: "DatabaseUpdated",
            title: "[SQLite DB Updated]",
            detail: $"Đã cập nhật thông tin sản phẩm '{product.Name}' (SKU: {product.Sku}).",
            status: "Success"
        );

        _logger.LogInformation("[CQRS Command] Đã cập nhật sản phẩm Id={Id}", product.Id);
        return true;
    }
}
