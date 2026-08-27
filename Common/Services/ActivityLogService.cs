using System.Collections.Concurrent;

namespace CQRS_Demo.Common.Services;

public class ActivityLogItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string CorrelationId { get; set; } = string.Empty;
    public string Category { get; set; } = "General"; // Command, Query, Pipeline, DomainEvent, Handler
    public string Stage { get; set; } = string.Empty;   // Step in the CQRS pipeline
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Status { get; set; } = "Info";      // Success, Info, Warning, Error
    public long? ElapsedMilliseconds { get; set; }
}

public interface IActivityLogService
{
    void Log(ActivityLogItem item);
    void Log(string category, string stage, string title, string detail, string status = "Info", string? correlationId = null, long? elapsedMs = null);
    IReadOnlyList<ActivityLogItem> GetRecentLogs(int count = 50);
    void Clear();
}

public class ActivityLogService : IActivityLogService
{
    private readonly ConcurrentQueue<ActivityLogItem> _logs = new();
    private const int MaxLogCount = 200;

    public void Log(ActivityLogItem item)
    {
        _logs.Enqueue(item);
        while (_logs.Count > MaxLogCount)
        {
            _logs.TryDequeue(out _);
        }
    }

    public void Log(string category, string stage, string title, string detail, string status = "Info", string? correlationId = null, long? elapsedMs = null)
    {
        Log(new ActivityLogItem
        {
            CorrelationId = correlationId ?? Guid.NewGuid().ToString("N")[..8],
            Category = category,
            Stage = stage,
            Title = title,
            Detail = detail,
            Status = status,
            ElapsedMilliseconds = elapsedMs
        });
    }

    public IReadOnlyList<ActivityLogItem> GetRecentLogs(int count = 50)
    {
        return _logs.Reverse().Take(count).ToList();
    }

    public void Clear()
    {
        _logs.Clear();
    }
}
