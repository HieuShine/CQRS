using FluentValidation;

namespace CQRS_Demo.Features.Products.Commands.CreateProduct;

/// <summary>
/// Validator tự động chạy trong ValidationBehavior trước khi tới CommandHandler
/// </summary>
public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(p => p.Name)
            .NotEmpty().WithMessage("Tên sản phẩm không được để trống.")
            .MinimumLength(3).WithMessage("Tên sản phẩm phải có ít nhất 3 ký tự.")
            .MaximumLength(200).WithMessage("Tên sản phẩm không được vượt quá 200 ký tự.");

        RuleFor(p => p.Sku)
            .NotEmpty().WithMessage("Mã SKU không được để trống.")
            .Matches(@"^[a-zA-Z0-9\-_]+$").WithMessage("Mã SKU chỉ được chứa chữ cái, số, gạch ngang (-) hoặc gạch dưới (_).")
            .Length(3, 50).WithMessage("Mã SKU phải có độ dài từ 3 đến 50 ký tự.");

        RuleFor(p => p.Price)
            .GreaterThan(0).WithMessage("Giá sản phẩm phải lớn hơn 0 VNĐ.");

        RuleFor(p => p.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Số lượng tồn kho không được âm.");
    }
}
