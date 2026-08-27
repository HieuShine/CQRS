using CQRS_Demo.Common.Exceptions;
using CQRS_Demo.Common.Services;
using FluentValidation;
using MediatR;

namespace CQRS_Demo.Common.Behaviors;

/// <summary>
/// Pipeline Behavior tự động validate mọi Request (Command/Query) thông qua FluentValidation
/// trước khi Request đi tới Handler.
/// </summary>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;
    private readonly IActivityLogService _activityLog;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators, IActivityLogService activityLog)
    {
        _validators = validators;
        _activityLog = activityLog;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var validationResults = await Task.WhenAll(
                _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

            var failures = validationResults
                .SelectMany(r => r.Errors)
                .Where(f => f != null)
                .ToList();

            if (failures.Count != 0)
            {
                var errorMessages = string.Join("; ", failures.Select(f => $"{f.PropertyName}: {f.ErrorMessage}"));
                _activityLog.Log(
                    category: "Pipeline",
                    stage: "ValidationFailed",
                    title: $"[Validation Failed] {requestName}",
                    detail: $"Phát hiện {failures.Count} lỗi xác thực: {errorMessages}",
                    status: "Error"
                );

                throw new CustomValidationException(failures);
            }

            _activityLog.Log(
                category: "Pipeline",
                stage: "ValidationPassed",
                title: $"[Validation Passed] {requestName}",
                detail: $"Tất cả các quy tắc FluentValidation đều hợp lệ.",
                status: "Success"
            );
        }

        return await next();
    }
}
