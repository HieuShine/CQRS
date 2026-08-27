namespace CQRS_Demo.Common.Services;

public interface ISyncSettingsService
{
    string SyncMode { get; set; }
    int EventualDelayMs { get; set; }
    long TotalCommandsCount { get; }
    long TotalQueriesCount { get; }
    void IncrementCommands();
    void IncrementQueries();
}

public class SyncSettingsService : ISyncSettingsService
{
    public string SyncMode { get; set; } = "Immediate";
    public int EventualDelayMs { get; set; } = 1500;

    private long _totalCommands = 0;
    private long _totalQueries = 0;

    public long TotalCommandsCount => Interlocked.Read(ref _totalCommands);
    public long TotalQueriesCount => Interlocked.Read(ref _totalQueries);

    public void IncrementCommands() => Interlocked.Increment(ref _totalCommands);
    public void IncrementQueries() => Interlocked.Increment(ref _totalQueries);
}
