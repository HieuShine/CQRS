using System.Diagnostics;
using CQRS_Demo.Common.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CQRS_Demo.Common.Behaviors;

/// <summary>
/// Pipeline Behavior đo thời gian thực thi của từng Command/Query và ghi log
/// </summary>
public class PerformanceLoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<PerformanceLoggingBehavior<TRequest, TResponse>> _logger;
    private readonly IActivityLogService _activityLog;

    public PerformanceLoggingBehavior(
        ILogger<PerformanceLoggingBehavior<TRequest, TResponse>> logger,
        IActivityLogService activityLog)
    {
        _logger = logger;
        _activityLog = activityLog;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        _activityLog.Log(
            category: "Pipeline",
            stage: "RequestReceived",
            title: $"[Request Received] {requestName}",
            detail: $"Bắt đầu tiếp nhận và xử lý {requestName}.",
            status: "Info"
        );

        try
        {
            var response = await next();
            stopwatch.Stop();

            var elapsedMilliseconds = stopwatch.ElapsedMilliseconds;

            _logger.LogInformation(
                "[CQRS Performance] Request {RequestName} xử lý xong trong {ElapsedMilliseconds} ms",
                requestName, elapsedMilliseconds);

            _activityLog.Log(
                category: "Pipeline",
                stage: "Completed",
                title: $"[Execution Completed] {requestName}",
                detail: $"Đã xử lý xong {requestName} thành công. Thời gian: {elapsedMilliseconds}ms",
                status: elapsedMilliseconds > 500 ? "Warning" : "Success",
                elapsedMs: elapsedMilliseconds
            );

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex,
                "[CQRS Performance] Request {RequestName} thất bại sau {ElapsedMilliseconds} ms: {Message}",
                requestName, stopwatch.ElapsedMilliseconds, ex.Message);
            throw;
        }
    }
}
