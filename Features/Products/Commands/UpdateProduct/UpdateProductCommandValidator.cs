using FluentValidation;

namespace CQRS_Demo.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Id sản phẩm không hợp lệ.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("Tên sản phẩm không được để trống.").MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().WithMessage("Mã SKU không được để trống.").MaximumLength(50);
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Giá bán phải lớn hơn 0 VNĐ.");
        RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0).WithMessage("Số lượng tồn kho không được âm.");
    }
}
