using FluentValidation;

namespace CQRS_Demo.Features.Products.Commands.CreateProduct;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên sản phẩm không được để trống.")
            .MaximumLength(200).WithMessage("Tên sản phẩm không được vượt quá 200 ký tự.");

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("Mã SKU không được để trống.")
            .MaximumLength(50).WithMessage("Mã SKU không được vượt quá 50 ký tự.")
            .Matches(@"^[A-Za-z0-9_-]+$").WithMessage("Mã SKU chỉ được chứa chữ cái, số, dấu gạch ngang (-) hoặc gạch dưới (_).");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Giá bán sản phẩm phải lớn hơn 0 VNĐ.");

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Số lượng tồn kho không được âm.");
    }
}
