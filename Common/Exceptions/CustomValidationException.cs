using FluentValidation.Results;

namespace CQRS_Demo.Common.Exceptions;

/// <summary>
/// Custom Validation Exception đóng gói danh sách lỗi từ FluentValidation
/// </summary>
public class CustomValidationException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public CustomValidationException() : base("Một hoặc nhiều lỗi xác thực dữ liệu đã xảy ra.")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public CustomValidationException(IEnumerable<ValidationFailure> failures) : this()
    {
        Errors = failures
            .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
            .ToDictionary(failureGroup => failureGroup.Key, failureGroup => failureGroup.ToArray());
    }
}
